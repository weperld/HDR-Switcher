using System.ComponentModel;

namespace HdrSwitcher.Models;

/// <summary>
/// 우측 패널의 보류 작업 모델입니다. DisplayItem을 래핑하고,
/// 적용 전에 사용자가 의도한 HDR 상태(PendingEnabled)를 보관합니다.
/// </summary>
public sealed class PendingItem(DisplayItem source) : INotifyPropertyChanged
{
    /// <summary>변경 대상이 되는 원본 디스플레이입니다.</summary>
    public DisplayItem Source { get; } = source;

    /// <summary>편의를 위한 UI 표시용 이름입니다.</summary>
    public string Name => Source.Name;

    /// <summary>원본 디스플레이가 HDR을 지원하는지 여부입니다.</summary>
    public bool Supported => Source.AdvancedColorSupported;

    private bool _pendingEnabled = false; // 초기값은 꺼짐; 항목별 또는 '모두 켜기/끄기' 버튼으로 변경할 수 있습니다.

    /// <summary>이 디스플레이에 적용하려는 사용자 의도의 HDR 상태입니다.</summary>
    public bool PendingEnabled
    {
        get => _pendingEnabled;
        set
        {
            if (_pendingEnabled == value) return;
            _pendingEnabled = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PendingEnabled)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}