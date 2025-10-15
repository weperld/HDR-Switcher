using Windows.Win32;
using Windows.Win32.Devices.Display;
using System;
using System.Runtime.InteropServices; // Marshal.SizeOf 사용
using System.Collections.Generic;
using HdrSwitcher.Models; // DisplayItem 사용

namespace HdrSwitcher.Services;

public static class HdrService
{
    /// <summary>
    /// 주어진 디스플레이 경로(타깃 측)에 대한 친숙한 모니터 이름을 조회합니다.
    /// DisplayConfigGetDeviceInfo를 통해 DISPLAYCONFIG_TARGET_DEVICE_NAME을 사용합니다.
    /// </summary>
    /// <param name="path">조회할 디스플레이 경로(타깃 정보 사용).</param>
    /// <returns>친숙한 모니터 이름. 사용할 수 없으면 빈 문자열.</returns>
    private static unsafe string GetFriendlyName(in DISPLAYCONFIG_PATH_INFO path)
    {
        // 1) 질의 구조체 준비
        var name = new DISPLAYCONFIG_TARGET_DEVICE_NAME
        {
            header = new DISPLAYCONFIG_DEVICE_INFO_HEADER
            {
                size = (uint)Marshal.SizeOf<DISPLAYCONFIG_TARGET_DEVICE_NAME>(),
                type = DISPLAYCONFIG_DEVICE_INFO_TYPE.DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME,
                adapterId = path.targetInfo.adapterId,
                id = path.targetInfo.id
            }
        };

        // 2) 네이티브 호출(반드시 header 포인터를 전달해야 함)
        PInvoke.DisplayConfigGetDeviceInfo(&name.header);

        // 3) 고정 버퍼를 C# 문자열로 변환
        ReadOnlySpan<char> span = MemoryMarshal.CreateSpan(ref name.monitorFriendlyDeviceName[0], 64);
        int len = span.IndexOf('\0');
        if (len < 0) len = span.Length;
        string friendly = new string(span.Slice(0, len));
        return friendly;
    }

    /// <summary>
    /// 현재 디스플레이를 열거하여 친숙한 이름, 식별자, HDR 지원 여부를 포함한 목록을 반환합니다.
    /// 안정적인 목록을 위해 먼저 DisplayConfig 데이터베이스를 조회하고, 필요 시 활성/전체 경로로 폴백합니다.
    /// </summary>
    public static unsafe List<DisplayItem> Enumerate()
    {
        var list = new List<DisplayItem>();

        // 1) 목록 안정성을 위해 데이터베이스 구성을 우선 사용
        DISPLAYCONFIG_PATH_INFO[] pathsToList;
        bool dbOk = TryQueryPaths(QUERY_DISPLAY_CONFIG_FLAGS.QDC_DATABASE_CURRENT, out var dbPaths, out _, out _, out _);
        if (dbOk && dbPaths.Length > 0)
        {
            pathsToList = dbPaths;
        }
        else
        {
            // 2) 활성 경로로 폴백, 그래도 실패하면 전체 경로에서 ACTIVE(0x1)만 필터링
            QUERY_DISPLAY_CONFIG_FLAGS activeFlags =
                QUERY_DISPLAY_CONFIG_FLAGS.QDC_ONLY_ACTIVE_PATHS |
                QUERY_DISPLAY_CONFIG_FLAGS.QDC_VIRTUAL_MODE_AWARE |
                QUERY_DISPLAY_CONFIG_FLAGS.QDC_INCLUDE_HMD;

            if (!TryQueryPaths(activeFlags, out var paths, out _, out _, out _))
            {
                var allFlags = QUERY_DISPLAY_CONFIG_FLAGS.QDC_ALL_PATHS |
                    QUERY_DISPLAY_CONFIG_FLAGS.QDC_VIRTUAL_MODE_AWARE |
                    QUERY_DISPLAY_CONFIG_FLAGS.QDC_INCLUDE_HMD;

                if (!TryQueryPaths(allFlags, out paths, out _, out _, out _))
                    return list; // give up

                // ACTIVE(0x1)만 유지
                paths = paths.Where(p => (((uint)p.flags) & 1u) != 0).ToArray(); // 0x1 = DISPLAYCONFIG_PATH_ACTIVE
                if (paths.Length == 0) return list;
            }

            pathsToList = paths;
        }

        // 3) 항목 구성: 친숙한 이름 + 식별자 + HDR 지원 여부
        foreach (ref readonly var path in pathsToList.AsSpan())
        {
            uint flags = GetAdvancedColorFlagsForPair(path.targetInfo.adapterId, path.targetInfo.id);
            if (flags == 0)
                flags = GetAdvancedColorFlagsForPair(path.sourceInfo.adapterId, path.sourceInfo.id);

            const uint ADV_SUPPORTED = 1u << 0; // Supported
            bool supported = (flags & ADV_SUPPORTED) != 0;

            string name = GetFriendlyName(in path);
            if (string.IsNullOrWhiteSpace(name)) name = "Display";

            list.Add(new DisplayItem
            {
                Name = name,
                AdapterId = path.targetInfo.adapterId,
                TargetId = path.targetInfo.id,
                AdvancedColorSupported = supported
            });
        }

        return list;
    }

    /// <summary>
    /// 특정 디스플레이 타깃에 Advanced Color(HDR) 상태를 적용합니다.
    /// </summary>
    /// <param name="d">디스플레이 항목(식별자로 AdapterId/TargetId를 사용).</param>
    /// <param name="enable">HDR를 켜면 true, 끄면 false.</param>
    /// <returns>Win32 오류 코드(0이면 성공).</returns>
    public static unsafe int SetHdrState(DisplayItem d, bool enable)
    {
        var set = new DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE
        {
            header = new DISPLAYCONFIG_DEVICE_INFO_HEADER
            {
                size = (uint)Marshal.SizeOf<DISPLAYCONFIG_SET_ADVANCED_COLOR_STATE>(),
                type = DISPLAYCONFIG_DEVICE_INFO_TYPE.DISPLAYCONFIG_DEVICE_INFO_SET_ADVANCED_COLOR_STATE,
                adapterId = d.AdapterId,
                id = d.TargetId
            }
        };

        set.Anonymous.value = enable ? 1u : 0u;

        return PInvoke.DisplayConfigSetDeviceInfo(&set.header);
    }

    /// <summary>
    /// 여러 디스플레이에 HDR 상태를 적용하고 결과 요약을 반환합니다.
    /// </summary>
    /// <param name="items">업데이트할 디스플레이 목록.</param>
    /// <param name="enable">HDR를 켜면 true, 끄면 false.</param>
    /// <returns>(성공 건수, 실패 목록(오류 코드 포함)) 튜플.</returns>
    public static (int success, List<(DisplayItem item, int err)> failures) SetHdrStateBatch(IEnumerable<DisplayItem> items, bool enable)
    {
        int ok = 0;
        var fails = new List<(DisplayItem, int)>();
        foreach (var it in items)
        {
            var err = SetHdrState(it, enable);
            if (err == 0) ok++;
            else fails.Add((it, err));
        }

        return (ok, fails);
    }

    /// <summary>
    /// 지정한 플래그로 DisplayConfig에서 경로/모드 배열을 조회합니다.
    /// </summary>
    /// <param name="flags">질의 플래그(예: QDC_DATABASE_CURRENT, QDC_ONLY_ACTIVE_PATHS).</param>
    /// <param name="paths">출력용 DISPLAYCONFIG_PATH_INFO 배열입니다.</param>
    /// <param name="modes">출력용 DISPLAYCONFIG_MODE_INFO 배열입니다.</param>
    /// <param name="count">경로 배열의 유효한 항목 수입니다.</param>
    /// <param name="err">Win32 오류 코드(성공 시 0)입니다.</param>
    /// <returns>성공 시 true, 실패 시 false입니다.</returns>
    private static unsafe bool TryQueryPaths(
        QUERY_DISPLAY_CONFIG_FLAGS flags,
        out DISPLAYCONFIG_PATH_INFO[] paths,
        out DISPLAYCONFIG_MODE_INFO[] modes,
        out int count,
        out int err)
    {
        paths = [];
        modes = [];
        count = 0;

        err = (int)PInvoke.GetDisplayConfigBufferSizes(flags, out uint pathCount, out uint modeCount);
        if (err != 0 || pathCount == 0)
            return false;

        paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
        modes = new DISPLAYCONFIG_MODE_INFO[modeCount];

        fixed (DISPLAYCONFIG_PATH_INFO* pPaths = paths)
        fixed (DISPLAYCONFIG_MODE_INFO* pModes = modes)
        {
            DISPLAYCONFIG_TOPOLOGY_ID topology;
            var qerr = (int)PInvoke.QueryDisplayConfig(flags, &pathCount, pPaths, &modeCount, pModes, &topology);
            if (qerr != 0 || pathCount == 0)
            {
                err = qerr;
                return false;
            }

            // 실제 개수에 맞게 배열 크기를 조정
            if (pathCount < paths.Length)
                Array.Resize(ref paths, (int)pathCount);
            count = (int)pathCount;
            return true;
        }
    }

    /// <summary>
    /// Queries DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO for the given adapter/id pair and returns flags.
    /// Returns 0 if the call fails.
    /// </summary>
    private static unsafe uint GetAdvancedColorFlagsForPair(Windows.Win32.Foundation.LUID adapterId, uint id)
    {
        var adv = new DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO
        {
            header = new DISPLAYCONFIG_DEVICE_INFO_HEADER
            {
                size = (uint)Marshal.SizeOf<DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO>(),
                type = DISPLAYCONFIG_DEVICE_INFO_TYPE.DISPLAYCONFIG_DEVICE_INFO_GET_ADVANCED_COLOR_INFO,
                adapterId = adapterId,
                id = id
            }
        };
        var rc = PInvoke.DisplayConfigGetDeviceInfo(&adv.header);
        return rc == 0 ? adv.Anonymous.value : 0u;
    }
}