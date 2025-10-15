using System.ComponentModel;
using Windows.Win32.Foundation;

namespace HdrSwitcher.Models;

/// <summary>
/// 단일 디스플레이 타깃을 표현하는 뷰 모델 항목입니다.
/// 친숙한 이름, 식별자, HDR 지원 여부, UI 선택 토글 상태를 포함합니다.
/// </summary>
public sealed class DisplayItem : INotifyPropertyChanged
{
    /// <summary>UI 표시용 친숙한 모니터 이름입니다.</summary>
    public string Name { get; init; } = "Display";

    /// <summary>어댑터 LUID(DisplayConfig API에서 사용하는 타깃 식별자)입니다.</summary>
    internal LUID AdapterId { get; init; }

    /// <summary>DisplayConfig API에서 사용하는 타깃 ID(어댑터 기준)입니다.</summary>
    public uint TargetId { get; init; }

    /// <summary>디스플레이가 Advanced Color(HDR) 지원을 보고하는지 여부입니다.</summary>
    public bool AdvancedColorSupported { get; init; }

    // ▼ UI 행 토글(선택/해제)
    private bool _isMarked;

    /// <summary>true이면 우측 보류 목록에 포함됩니다.</summary>
    public bool IsMarked
    {
        get => _isMarked;
        set
        {
            if (_isMarked == value) return;
            _isMarked = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsMarked)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}