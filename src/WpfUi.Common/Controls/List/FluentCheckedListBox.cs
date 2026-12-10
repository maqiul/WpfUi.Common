using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// Fluent 复选列表框。勾选框复用 <see cref="FluentCheckBox"/> 的视觉，行高与选中指示条同列表框。
    /// 勾选状态按索引保存，因此虚拟化滚动出去再回来也不会丢。
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 复选列表框；ItemCheck 可否决单次勾选，CheckedItems / CheckedIndices 读取结果。")]
    public class FluentCheckedListBox : FluentListBox
    {
        static FluentCheckedListBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCheckedListBox), new FrameworkPropertyMetadata(typeof(FluentCheckedListBox)));
        }

        public FluentCheckedListBox()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>点击整行时是否同时切换勾选。</summary>
        [Category("Fluent UI")]
        [Description("点击整行时是否同时切换勾选。")]
        public static readonly DependencyProperty CheckOnClickProperty = DependencyProperty.Register(
            "CheckOnClick",
            typeof(bool),
            typeof(FluentCheckedListBox),
            new PropertyMetadata(true));

        public bool CheckOnClick
        {
            get { return (bool)GetValue(CheckOnClickProperty); }
            set { SetValue(CheckOnClickProperty, value); }
        }

        /// <summary>是否允许不确定态（横杠）。</summary>
        [Category("Fluent UI")]
        [Description("是否允许不确定态。")]
        public static readonly DependencyProperty ThreeStateProperty = DependencyProperty.Register(
            "ThreeState",
            typeof(bool),
            typeof(FluentCheckedListBox),
            new PropertyMetadata(false));

        public bool ThreeState
        {
            get { return (bool)GetValue(ThreeStateProperty); }
            set { SetValue(ThreeStateProperty, value); }
        }

        /// <summary>勾选状态即将变化时触发，置 <see cref="FluentItemCheckEventArgs.Cancel"/> 可否决。</summary>
        public event EventHandler<FluentItemCheckEventArgs> ItemCheck;

        /// <summary>当前处于勾选态的条目快照。</summary>
        public IList CheckedItems
        {
            get
            {
                var result = new List<object>();
                for (int i = 0; i < _states.Count; i++)
                {
                    if (_states[i] == CheckState.Checked && i < Items.Count)
                    {
                        result.Add(Items[i]);
                    }
                }

                return result;
            }
        }

        /// <summary>当前处于勾选态的索引。</summary>
        public IEnumerable<int> CheckedIndices
        {
            get
            {
                for (int i = 0; i < _states.Count; i++)
                {
                    if (_states[i] == CheckState.Checked)
                    {
                        yield return i;
                    }
                }
            }
        }

        private readonly List<CheckState> _states = new List<CheckState>();

        /// <summary>条目勾选状态；未勾选 false、勾选 true、不确定 null。</summary>
        public bool? GetItemChecked(int index)
        {
            CheckState state = GetItemCheckState(index);
            return state == CheckState.Indeterminate ? (bool?)null : state == CheckState.Checked;
        }

        public void SetItemChecked(int index, bool value)
        {
            SetItemCheckState(index, value ? CheckState.Checked : CheckState.Unchecked);
        }

        public CheckState GetItemCheckState(int index)
        {
            if (index < 0 || index >= _states.Count)
            {
                throw new ArgumentOutOfRangeException("index");
            }

            return _states[index];
        }

        /// <summary>代码设置勾选状态，同样走 <see cref="ItemCheck"/> 否决流程。</summary>
        public void SetItemCheckState(int index, CheckState value)
        {
            if (index < 0 || index >= _states.Count)
            {
                throw new ArgumentOutOfRangeException("index");
            }

            if (value == CheckState.Indeterminate && !ThreeState)
            {
                throw new InvalidEnumArgumentException("value", (int)value, typeof(CheckState));
            }

            ApplyState(index, value);
        }

        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            return item is FluentCheckedListBoxItem;
        }

        protected override DependencyObject GetContainerForItemOverride()
        {
            return new FluentCheckedListBoxItem();
        }

        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            base.PrepareContainerForItemOverride(element, item);

            FluentCheckedListBoxItem container = element as FluentCheckedListBoxItem;
            if (container == null)
            {
                return;
            }

            int index = ItemContainerGenerator.IndexFromContainer(container);
            container.Owner = this;
            container.Index = index;
            container.SetState(index >= 0 && index < _states.Count ? _states[index] : CheckState.Unchecked);
        }

        protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            SyncStates();
        }

        /// <summary>条目集合变化后把状态表补齐到同一长度，索引语义与 WinformUi 一致。</summary>
        private void SyncStates()
        {
            while (_states.Count < Items.Count)
            {
                _states.Add(CheckState.Unchecked);
            }

            while (_states.Count > Items.Count)
            {
                _states.RemoveAt(_states.Count - 1);
            }
        }

        internal bool RequestCheck(int index, CheckState next)
        {
            if (index < 0 || index >= _states.Count)
            {
                return false;
            }

            return ApplyState(index, next);
        }

        private bool ApplyState(int index, CheckState next)
        {
            CheckState previous = _states[index];
            if (previous == next)
            {
                return false;
            }

            var args = new FluentItemCheckEventArgs(index, previous, next, index < Items.Count ? Items[index] : null);
            EventHandler<FluentItemCheckEventArgs> handler = ItemCheck;
            if (handler != null)
            {
                handler(this, args);
            }

            if (args.Cancel)
            {
                return false;
            }

            _states[index] = next;
            SyncContainer(index);
            return true;
        }

        private void SyncContainer(int index)
        {
            FluentCheckedListBoxItem container = ItemContainerGenerator.ContainerFromIndex(index) as FluentCheckedListBoxItem;
            if (container != null)
            {
                container.SetState(_states[index]);
            }
        }
    }

    /// <summary>条目勾选状态。WPF 没有 WinForms 的 CheckState，这里按同名对齐。</summary>
    public enum CheckState
    {
        /// <summary>未勾选。</summary>
        Unchecked,

        /// <summary>已勾选。</summary>
        Checked,

        /// <summary>不确定态，仅在宿主允许三态时出现。</summary>
        Indeterminate
    }

    /// <summary><see cref="FluentCheckedListBox.ItemCheck"/> 的参数。</summary>
    public sealed class FluentItemCheckEventArgs : EventArgs
    {
        public FluentItemCheckEventArgs(int index, CheckState currentState, CheckState newValue, object item)
        {
            Index = index;
            CurrentState = currentState;
            NewValue = newValue;
            Item = item;
        }

        /// <summary>条目索引。</summary>
        public int Index { get; private set; }

        /// <summary>变化前的状态。</summary>
        public CheckState CurrentState { get; private set; }

        /// <summary>即将写入的状态；置 <see cref="Cancel"/> 可阻止。</summary>
        public CheckState NewValue { get; set; }

        /// <summary>对应的数据条目。</summary>
        public object Item { get; private set; }

        /// <summary>置为 true 时本次勾选被否决，界面回退。</summary>
        public bool Cancel { get; set; }
    }

    /// <summary><see cref="FluentCheckedListBox"/> 的条目容器：勾选状态与整行点击行为都在这里。</summary>
    public class FluentCheckedListBoxItem : ListBoxItem
    {
        static FluentCheckedListBoxItem()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentCheckedListBoxItem), new FrameworkPropertyMetadata(typeof(FluentCheckedListBoxItem)));
        }

        /// <summary>勾选状态；未勾选 false、勾选 true、不确定 null。</summary>
        public static readonly DependencyProperty CheckStateProperty = DependencyProperty.Register(
            "CheckState",
            typeof(CheckState),
            typeof(FluentCheckedListBoxItem),
            new PropertyMetadata(CheckState.Unchecked));

        public CheckState CheckState
        {
            get { return (CheckState)GetValue(CheckStateProperty); }
            private set { SetValue(CheckStateProperty, value); }
        }

        /// <summary>条目索引，由宿主列表写入。</summary>
        public static readonly DependencyProperty IndexProperty = DependencyProperty.Register(
            "Index",
            typeof(int),
            typeof(FluentCheckedListBoxItem),
            new PropertyMetadata(-1));

        public int Index
        {
            get { return (int)GetValue(IndexProperty); }
            internal set { SetValue(IndexProperty, value); }
        }

        internal FluentCheckedListBox Owner { get; set; }

        internal void SetState(CheckState state)
        {
            CheckState = state;
        }

        /// <summary>切换勾选，走宿主的否决流程。</summary>
        public void ToggleCheck()
        {
            if (Owner == null)
            {
                return;
            }

            CheckState next = NextState(CheckState, Owner.ThreeState);
            if (!Owner.RequestCheck(Index, next))
            {
                // 被否决或状态没变：把容器拉回状态表里的值
                SetState(Index >= 0 ? Owner.GetItemCheckState(Index) : CheckState.Unchecked);
            }
        }

        internal static CheckState NextState(CheckState current, bool threeState)
        {
            switch (current)
            {
                case CheckState.Unchecked:
                    return CheckState.Checked;
                case CheckState.Checked:
                    return threeState ? CheckState.Indeterminate : CheckState.Unchecked;
                default:
                    return CheckState.Unchecked;
            }
        }

        /// <summary>整行点击按 CheckOnClick 决定；落在勾选框区域（左侧 34）内始终切换。</summary>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (Owner != null && (Owner.CheckOnClick || e.GetPosition(this).X < 34))
            {
                ToggleCheck();
            }

            base.OnMouseLeftButtonDown(e);
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Space && Owner != null)
            {
                ToggleCheck();
                e.Handled = true;
                return;
            }

            base.OnPreviewKeyDown(e);
        }
    }
}
