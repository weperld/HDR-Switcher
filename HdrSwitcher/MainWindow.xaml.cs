using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using HdrSwitcher.Models;
using HdrSwitcher.Services;

namespace HdrSwitcher
{
    /// <summary>
    /// 디스플레이를 나열하고 HDR 전환을 일괄 적용하는 메인 응용 프로그램 창입니다.
    /// </summary>
    public partial class MainWindow : Window
    {
        private ObservableCollection<DisplayItem> _items = [];
        private readonly ObservableCollection<PendingItem> _pending = [];

        public MainWindow()
        {
            InitializeComponent();
            Loaded += (_, __) => LoadDisplays();
        }

        // 리스트 뷰 항목 클릭(선택) 방지: 토글 버튼 클릭은 허용
        private void ListViewItem_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is DependencyObject d)
            {
                // 토글 버튼 또는 그 자손이면 허용
                var toggle = FindAncestor<ToggleButton>(d);
                if (toggle != null)
                    return;
            }

            // 그 외에는 항목 클릭을 막아 선택되지 않게 함
            e.Handled = true;
        }

        private void DisplayList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // 선택을 유지하지 않음 (항상 해제)
            if (sender is ListView lv)
            {
                lv.SelectedItems.Clear();
            }

            e.Handled = true;
        }

        private static T? FindAncestor<T>(DependencyObject? current)
            where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T t)
                    return t;
                current = VisualTreeHelper.GetParent(current);
            }

            return null;
        }

        /// <summary>
        /// 디스플레이 목록을 새로고침하고 항목 변경 이벤트를 구독하며, 우측 보류 목록을 재구성합니다.
        /// </summary>
        private void LoadDisplays()
        {
            // 좌측 리스트 새로고침
            var list = HdrService.Enumerate();
            _items = new ObservableCollection<DisplayItem>(list);
            DisplayList.ItemsSource = _items;

            // 행 토글 변경 이벤트 연결
            foreach (var it in _items)
                it.PropertyChanged += OnItemPropertyChanged;

            // 우측 보류 목록 재구성
            RebuildPendingFromMarked();
            UpdateSelectionUi();
        }

        private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(DisplayItem.IsMarked))
            {
                RebuildPendingFromMarked();
                UpdateSelectionUi();
            }
        }

        private void RebuildPendingFromMarked()
        {
            _pending.Clear();
            foreach (var it in _items.Where(i => i.IsMarked))
                _pending.Add(new PendingItem(it));
            PendingList.ItemsSource = _pending;
        }

        private void UpdateSelectionUi()
        {
            // 선택 상태 표시 UI 제거에 따라 현재는 동작 없음
        }

        // 모두 켬/모두 끔: 보류 토글만 바꿈 (즉시 시스템 적용 아님)
        /// <summary>
        /// 보류 항목 중 HDR을 지원하는 모든 항목에 대해 PendingEnabled=true를 설정합니다.
        /// </summary>
        private void AllOn_Click(object sender, RoutedEventArgs e)
        {
            foreach (var p in _pending.Where(p => p.Supported)) p.PendingEnabled = true;
        }
        /// <summary>
        /// 보류 항목 중 HDR을 지원하는 모든 항목에 대해 PendingEnabled=false를 설정합니다.
        /// </summary>
        private void AllOff_Click(object sender, RoutedEventArgs e)
        {
            foreach (var p in _pending.Where(p => p.Supported)) p.PendingEnabled = false;
        }

        /// <summary>
        /// 보류 중인 HDR 상태를 지원되는 각 디스플레이에 적용하고 결과 요약을 표시합니다.
        /// </summary>
        private void Apply_Click(object sender, RoutedEventArgs e)
        {
            if (_pending.Count == 0)
            {
                MessageBox.Show("토글된(선택된) 항목이 없습니다.", "HDR 전환", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            int ok = 0;
            var fails = new List<(string name, int err)>();

            foreach (var p in _pending)
            {
                if (!p.Supported) continue; // 미지원은 스킵

                var err = HdrService.SetHdrState(p.Source, p.PendingEnabled);
                if (err == 0) ok++;
                else fails.Add((p.Source.Name, err));
            }

            if (fails.Count == 0)
                MessageBox.Show($"{ok}개 디스플레이에 적용 완료", "HDR 전환", MessageBoxButton.OK, MessageBoxImage.Information);
            else
            {
                var msg = string.Join("\n", fails.Select(f => $"{f.name}: 0x{f.err:X8}"));
                MessageBox.Show($"성공 {ok}개, 실패 {fails.Count}개\n\n{msg}", "HDR 전환 결과", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            // 실제 상태 재조회 및 보류 목록 재구성
            LoadDisplays();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => LoadDisplays();
        private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

        // 좌측 리스트뷰 상단: 모두 선택/모두 해제
        /// <summary>
        /// 좌측 목록에서 HDR을 지원하는 모든 디스플레이를 선택(표시)합니다.
        /// </summary>
        private void SelectAllLeft_Click(object sender, RoutedEventArgs e)
        {
            foreach (var it in _items.Where(i => i.AdvancedColorSupported))
                it.IsMarked = true;
        }
        /// <summary>
        /// 좌측 목록에서 HDR을 지원하는 모든 디스플레이의 선택을 해제합니다.
        /// </summary>
        private void DeselectAllLeft_Click(object sender, RoutedEventArgs e)
        {
            foreach (var it in _items.Where(i => i.AdvancedColorSupported))
                it.IsMarked = false;
        }
    }
}