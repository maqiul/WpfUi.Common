using System;
using System.Globalization;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 自绘控件的 UI 自动化（UIA）桥接。
    /// <para>
    /// 库里继承 WPF 原生基类的控件（<see cref="FluentButton"/>、<see cref="FluentListBox"/>、<see cref="FluentDataGrid"/> 等）
    /// 自带自动化对等体，无需在此登记；本文件只覆盖纯 <c>OnRender</c> 自绘、否则在辅助功能树里完全不可见的交互控件。
    /// </para>
    /// <para>
    /// 统一口径：数值连续的控件（评分、区间滑块、对比滑块、分页）暴露 <see cref="IRangeValueProvider"/>，
    /// 离散取值的控件（点赞、取色器、日期时间钟）暴露 <see cref="IValueProvider"/>；容器型控件（穿梭框、封面、
    /// 功能区、属性表）只声明 <see cref="AutomationControlType"/> 与类名，内部真实元素（列表、按钮）由 WPF 自行生成子对等体。
    /// 对等体还在宿主值变化事件里补发 UIA 属性变更通知，使讲述人（Narrator）无需重新获取焦点即可读出新高低。
    /// </para>
    /// </summary>
    internal static class FluentAutomationPeers
    {
        /// <summary>把双精度值格式化成 UIA 友好的定长字符串，避免受当前区域设置影响。</summary>
        /// <param name="value">待格式化的值。</param>
        /// <returns>不变区域设置下的字符串。</returns>
        internal static string Format(double value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>把整数值格式化成 UIA 友好的字符串。</summary>
        /// <param name="value">待格式化的值。</param>
        /// <returns>不变区域设置下的字符串。</returns>
        internal static string Format(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>把区间两端拼成 <c>ItemStatus</c> 用的中性文本（<c>下限 - 上限</c>），不含任何自然语言。</summary>
        /// <param name="lower">区间下限。</param>
        /// <param name="upper">区间上限。</param>
        /// <returns>可直接朗读的中性状态串。</returns>
        internal static string FormatRange(double lower, double upper)
        {
            return Format(lower) + " - " + Format(upper);
        }
    }

    /// <summary>
    /// <see cref="FluentThumbRate"/> 的自动化对等体：按按钮上报，取值面用 <see cref="IValueProvider"/>
    /// 承载 <c>-1 / 0 / 1</c>（踩 / 未选 / 赞），与 <c>Value</c> 依赖属性双向可写。
    /// </summary>
    internal sealed class FluentThumbRateAutomationPeer : FrameworkElementAutomationPeer, IValueProvider
    {
        private readonly FluentThumbRate _owner;
        private int _lastValue;

        /// <summary>构造对等体并订阅宿主值变化。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentThumbRateAutomationPeer(FluentThumbRate owner)
            : base(owner)
        {
            _owner = owner;
            _lastValue = owner.Value;
            owner.ValueChanged += OnOwnerValueChanged;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Button;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentThumbRate";
        }

        /// <inheritdoc />
        public override object GetPattern(PatternInterface patternInterface)
        {
            if (patternInterface == PatternInterface.Value)
            {
                return this;
            }

            return base.GetPattern(patternInterface);
        }

        private void OnOwnerValueChanged(object sender, EventArgs e)
        {
            int previous = _lastValue;
            int current = _owner.Value;
            _lastValue = current;
            RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty,
                FluentAutomationPeers.Format(previous), FluentAutomationPeers.Format(current));
        }

        /// <summary>禁用态下不可写值。</summary>
        public bool IsReadOnly
        {
            get { return !_owner.IsEnabled; }
        }

        /// <summary>当前评分的字符串形式（<c>1</c> / <c>0</c> / <c>-1</c>）。</summary>
        public string Value
        {
            get { return FluentAutomationPeers.Format(_owner.Value); }
        }

        /// <summary>写入评分，越界由依赖属性自身收敛。</summary>
        /// <param name="value">整数字符串形式的评分。</param>
        public void SetValue(string value)
        {
            int parsed;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                _owner.Value = parsed;
            }
        }
    }

    /// <summary>
    /// <see cref="FluentRatingControl"/> 的自动化对等体：以 <see cref="AutomationControlType.Slider"/>
    /// 承载星级，值面是 <c>0..Maximum</c> 的整数区间，只读态映射到 <see cref="IRangeValueProvider.IsReadOnly"/>。
    /// </summary>
    internal sealed class FluentRatingControlAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
    {
        private readonly FluentRatingControl _owner;
        private int _lastValue;

        /// <summary>构造对等体并订阅宿主值变化。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentRatingControlAutomationPeer(FluentRatingControl owner)
            : base(owner)
        {
            _owner = owner;
            _lastValue = owner.Value;
            owner.ValueChanged += OnOwnerValueChanged;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Slider;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentRatingControl";
        }

        /// <inheritdoc />
        public override object GetPattern(PatternInterface patternInterface)
        {
            if (patternInterface == PatternInterface.RangeValue)
            {
                return this;
            }

            return base.GetPattern(patternInterface);
        }

        /// <inheritdoc />
        protected override string GetItemStatusCore()
        {
            return FluentAutomationPeers.Format(_owner.Value) + " / " + FluentAutomationPeers.Format(_owner.Maximum);
        }

        private void OnOwnerValueChanged(object sender, EventArgs e)
        {
            int previous = _lastValue;
            int current = _owner.Value;
            _lastValue = current;
            RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, (double)previous, (double)current);
        }

        /// <summary>只读评分不可写。</summary>
        public bool IsReadOnly
        {
            get { return _owner.ReadOnly || !_owner.IsEnabled; }
        }

        /// <summary>最小星级 0。</summary>
        public double Minimum
        {
            get { return 0.0; }
        }

        /// <summary>最大星级，即 <see cref="FluentRatingControl.Maximum"/>。</summary>
        public double Maximum
        {
            get { return _owner.Maximum; }
        }

        /// <summary>单击一星的步长。</summary>
        public double LargeChange
        {
            get { return 1.0; }
        }

        /// <summary>键盘左右键的步长。</summary>
        public double SmallChange
        {
            get { return 1.0; }
        }

        /// <summary>当前星数。</summary>
        public double Value
        {
            get { return _owner.Value; }
        }

        /// <summary>写入星数，越界由依赖属性自身收敛。</summary>
        /// <param name="value">目标星数。</param>
        public void SetValue(double value)
        {
            _owner.Value = (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
    }

    /// <summary>
    /// <see cref="FluentRangeSlider"/> 的自动化对等体：值面跟随 <c>ActiveThumb</c> 指向的手柄，
    /// 因此读写落在用户当前操作的那一端；区间全貌用 <c>ItemStatus</c> 以 <c>下限 - 上限</c> 的形式给出。
    /// </summary>
    internal sealed class FluentRangeSliderAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
    {
        private readonly FluentRangeSlider _owner;
        private double _lastValue;

        /// <summary>构造对等体并订阅宿主值变化。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentRangeSliderAutomationPeer(FluentRangeSlider owner)
            : base(owner)
        {
            _owner = owner;
            _lastValue = owner.ActiveThumb == 2 ? owner.UpperValue : owner.LowerValue;
            owner.ValueChanged += OnOwnerValueChanged;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Slider;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentRangeSlider";
        }

        /// <inheritdoc />
        public override object GetPattern(PatternInterface patternInterface)
        {
            if (patternInterface == PatternInterface.RangeValue)
            {
                return this;
            }

            return base.GetPattern(patternInterface);
        }

        /// <inheritdoc />
        protected override string GetItemStatusCore()
        {
            return FluentAutomationPeers.FormatRange(_owner.LowerValue, _owner.UpperValue);
        }

        private void OnOwnerValueChanged(object sender, EventArgs e)
        {
            double previous = _lastValue;
            double current = _owner.ActiveThumb == 2 ? _owner.UpperValue : _owner.LowerValue;
            _lastValue = current;
            RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, previous, current);
        }

        /// <summary>禁用态不可写。</summary>
        public bool IsReadOnly
        {
            get { return !_owner.IsEnabled; }
        }

        /// <summary>量程下限。</summary>
        public double Minimum
        {
            get { return _owner.Minimum; }
        }

        /// <summary>量程上限。</summary>
        public double Maximum
        {
            get { return _owner.Maximum; }
        }

        /// <summary>拖拽/键盘的单步量程比例，与控件内部步进算法同口径（百分之一量程）。</summary>
        public double LargeChange
        {
            get { return Step(10.0); }
        }

        /// <summary>微调步长。</summary>
        public double SmallChange
        {
            get { return Step(1.0); }
        }

        private double Step(double factor)
        {
            double span = Math.Max(0.0, _owner.Maximum - _owner.Minimum);
            return span / 100.0 * factor;
        }

        /// <summary>活动手柄的当前值。</summary>
        public double Value
        {
            get { return _owner.ActiveThumb == 2 ? _owner.UpperValue : _owner.LowerValue; }
        }

        /// <summary>把值写回活动手柄，另一端保持不变。</summary>
        /// <param name="value">目标值。</param>
        public void SetValue(double value)
        {
            if (_owner.ActiveThumb == 2)
            {
                _owner.Select(_owner.LowerValue, value);
            }
            else
            {
                _owner.Select(value, _owner.UpperValue);
            }
        }
    }

    /// <summary>
    /// <see cref="FluentCompareSlider"/> 的自动化对等体：分割线位置以 0..100 的百分比上报，
    /// 步进与键盘（←/→ ±1、Shift ±10）保持一致。
    /// </summary>
    internal sealed class FluentCompareSliderAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
    {
        private readonly FluentCompareSlider _owner;
        private double _lastValue;

        /// <summary>构造对等体并订阅宿主值变化。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentCompareSliderAutomationPeer(FluentCompareSlider owner)
            : base(owner)
        {
            _owner = owner;
            _lastValue = owner.Value;
            owner.ValueChanged += OnOwnerValueChanged;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Slider;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentCompareSlider";
        }

        /// <inheritdoc />
        public override object GetPattern(PatternInterface patternInterface)
        {
            if (patternInterface == PatternInterface.RangeValue)
            {
                return this;
            }

            return base.GetPattern(patternInterface);
        }

        /// <inheritdoc />
        protected override string GetItemStatusCore()
        {
            return FluentAutomationPeers.Format(_owner.Value) + "%";
        }

        private void OnOwnerValueChanged(object sender, EventArgs e)
        {
            double previous = _lastValue;
            double current = _owner.Value;
            _lastValue = current;
            RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, previous, current);
        }

        /// <summary>禁用态不可写。</summary>
        public bool IsReadOnly
        {
            get { return !_owner.IsEnabled; }
        }

        /// <summary>百分比下限 0。</summary>
        public double Minimum
        {
            get { return 0.0; }
        }

        /// <summary>百分比上限 100。</summary>
        public double Maximum
        {
            get { return 100.0; }
        }

        /// <summary>Shift 组合键步长。</summary>
        public double LargeChange
        {
            get { return 10.0; }
        }

        /// <summary>方向键步长。</summary>
        public double SmallChange
        {
            get { return 1.0; }
        }

        /// <summary>当前分割线位置。</summary>
        public double Value
        {
            get { return _owner.Value; }
        }

        /// <summary>写入分割线位置（百分比）。</summary>
        /// <param name="value">目标百分比。</param>
        public void SetValue(double value)
        {
            _owner.Value = value;
        }
    }

    /// <summary>
    /// <see cref="FluentPreviewSlider"/> 的自动化对等体：值域就是控件的 <c>Minimum..Maximum</c>，
    /// 步进沿用控件内部的百分之一量程算法。
    /// </summary>
    internal sealed class FluentPreviewSliderAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
    {
        private readonly FluentPreviewSlider _owner;
        private double _lastValue;

        /// <summary>构造对等体并订阅宿主值变化。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentPreviewSliderAutomationPeer(FluentPreviewSlider owner)
            : base(owner)
        {
            _owner = owner;
            _lastValue = owner.Value;
            owner.ValueChanged += OnOwnerValueChanged;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Slider;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentPreviewSlider";
        }

        /// <inheritdoc />
        public override object GetPattern(PatternInterface patternInterface)
        {
            if (patternInterface == PatternInterface.RangeValue)
            {
                return this;
            }

            return base.GetPattern(patternInterface);
        }

        private void OnOwnerValueChanged(object sender, EventArgs e)
        {
            double previous = _lastValue;
            double current = _owner.Value;
            _lastValue = current;
            RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, previous, current);
        }

        /// <summary>禁用态不可写。</summary>
        public bool IsReadOnly
        {
            get { return !_owner.IsEnabled; }
        }

        /// <summary>量程下限。</summary>
        public double Minimum
        {
            get { return _owner.Minimum; }
        }

        /// <summary>量程上限。</summary>
        public double Maximum
        {
            get { return _owner.Maximum; }
        }

        /// <summary>粗步长（百分之十量程）。</summary>
        public double LargeChange
        {
            get { return Step(10.0); }
        }

        /// <summary>细步长（百分之一量程）。</summary>
        public double SmallChange
        {
            get { return Step(1.0); }
        }

        private double Step(double factor)
        {
            double span = Math.Max(0.0, _owner.Maximum - _owner.Minimum);
            return span / 100.0 * factor;
        }

        /// <summary>当前进度值。</summary>
        public double Value
        {
            get { return _owner.Value; }
        }

        /// <summary>写入进度值。</summary>
        /// <param name="value">目标值。</param>
        public void SetValue(double value)
        {
            _owner.Value = value;
        }
    }

    /// <summary>
    /// <see cref="FluentPagination"/> 的自动化对等体：页码天然是「上下调节」语义，
    /// 故用 <see cref="AutomationControlType.Spinner"/> 承载 <c>1..PageCount</c> 的区间值。
    /// </summary>
    internal sealed class FluentPaginationAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
    {
        private readonly FluentPagination _owner;
        private int _lastPageIndex;

        /// <summary>构造对等体并订阅宿主页码变化。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentPaginationAutomationPeer(FluentPagination owner)
            : base(owner)
        {
            _owner = owner;
            _lastPageIndex = owner.PageIndex;
            owner.PageIndexChanged += OnOwnerPageIndexChanged;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Spinner;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentPagination";
        }

        /// <inheritdoc />
        public override object GetPattern(PatternInterface patternInterface)
        {
            if (patternInterface == PatternInterface.RangeValue)
            {
                return this;
            }

            return base.GetPattern(patternInterface);
        }

        /// <inheritdoc />
        protected override string GetItemStatusCore()
        {
            return FluentAutomationPeers.Format(_owner.PageIndex) + " / " + FluentAutomationPeers.Format(_owner.PageCount);
        }

        private void OnOwnerPageIndexChanged(object sender, FluentPaginationEventArgs e)
        {
            int previous = _lastPageIndex;
            int current = _owner.PageIndex;
            _lastPageIndex = current;
            RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, (double)previous, (double)current);
        }

        /// <summary>禁用态不可写。</summary>
        public bool IsReadOnly
        {
            get { return !_owner.IsEnabled || _owner.PageCount <= 1; }
        }

        /// <summary>首页（1 起）。</summary>
        public double Minimum
        {
            get { return 1.0; }
        }

        /// <summary>末页。</summary>
        public double Maximum
        {
            get
            {
                int count = _owner.PageCount;
                return count < 1 ? 1.0 : count;
            }
        }

        /// <summary>一次翻一页。</summary>
        public double LargeChange
        {
            get { return 1.0; }
        }

        /// <summary>一次翻一页。</summary>
        public double SmallChange
        {
            get { return 1.0; }
        }

        /// <summary>当前页码。</summary>
        public double Value
        {
            get { return _owner.PageIndex; }
        }

        /// <summary>跳转到指定页。</summary>
        /// <param name="value">目标页码（1 起）。</param>
        public void SetValue(double value)
        {
            _owner.PageIndex = (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }
    }

    /// <summary>
    /// <see cref="FluentColorPicker"/> 的自动化对等体：以十六进制串（<c>#AARRGGBB</c>）读写颜色，
    /// 写入解析失败时静默忽略，避免辅助技术投递脏值时把控件打崩。
    /// </summary>
    internal sealed class FluentColorPickerAutomationPeer : FrameworkElementAutomationPeer, IValueProvider
    {
        private readonly FluentColorPicker _owner;

        /// <summary>构造对等体。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentColorPickerAutomationPeer(FluentColorPicker owner)
            : base(owner)
        {
            _owner = owner;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Group;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentColorPicker";
        }

        /// <inheritdoc />
        public override object GetPattern(PatternInterface patternInterface)
        {
            if (patternInterface == PatternInterface.Value)
            {
                return this;
            }

            return base.GetPattern(patternInterface);
        }

        /// <summary>禁用态不可写。</summary>
        public bool IsReadOnly
        {
            get { return !_owner.IsEnabled; }
        }

        /// <summary>当前颜色的十六进制表示。</summary>
        public string Value
        {
            get { return _owner.Color.ToString(); }
        }

        /// <summary>按十六进制写入颜色，解析失败保持原值。</summary>
        /// <param name="value">形如 <c>#RRGGBB</c> 或 <c>#AARRGGBB</c> 的颜色串。</param>
        public void SetValue(string value)
        {
            Color parsed;
            if (FluentColorPicker.TryParseHex(value, out parsed))
            {
                _owner.Color = parsed;
            }
        }
    }

    /// <summary>
    /// <see cref="FluentCalendarWithClock"/> 的自动化对等体：控制类型取 <see cref="AutomationControlType.Calendar"/>，
    /// 值面是只读的 <c>yyyy-MM-dd HH:mm:ss</c> 定长串（区域无关，便于辅助技术解析）。
    /// </summary>
    internal sealed class FluentCalendarWithClockAutomationPeer : FrameworkElementAutomationPeer, IValueProvider
    {
        private readonly FluentCalendarWithClock _owner;

        /// <summary>构造对等体。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentCalendarWithClockAutomationPeer(FluentCalendarWithClock owner)
            : base(owner)
        {
            _owner = owner;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Calendar;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentCalendarWithClock";
        }

        /// <inheritdoc />
        public override object GetPattern(PatternInterface patternInterface)
        {
            if (patternInterface == PatternInterface.Value)
            {
                return this;
            }

            return base.GetPattern(patternInterface);
        }

        /// <summary>该控件的选中时间是内部状态，只能通过日历/时钟交互改变。</summary>
        public bool IsReadOnly
        {
            get { return true; }
        }

        /// <summary>当前选中的日期时间。</summary>
        public string Value
        {
            get { return _owner.SelectedDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture); }
        }

        /// <summary>只读值面，调用无效果。</summary>
        /// <param name="value">被忽略的输入。</param>
        public void SetValue(string value)
        {
        }
    }

    /// <summary>
    /// <see cref="FluentTransfer"/> 的自动化对等体：本身只是分组容器，
    /// 两侧列表与四个移动按钮都是真实元素，由 WPF 自动生成子对等体。
    /// </summary>
    internal sealed class FluentTransferAutomationPeer : FrameworkElementAutomationPeer
    {
        private readonly FluentTransfer _owner;

        /// <summary>构造对等体。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentTransferAutomationPeer(FluentTransfer owner)
            : base(owner)
        {
            _owner = owner;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Group;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentTransfer";
        }

        /// <inheritdoc />
        protected override string GetItemStatusCore()
        {
            return FluentAutomationPeers.Format(_owner.TargetItems.Count) + " / " +
                FluentAutomationPeers.Format(_owner.SourceItems.Count + _owner.TargetItems.Count);
        }
    }

    /// <summary>
    /// <see cref="FluentCoverView"/> 的自动化对等体：封面视图是自绘列表，
    /// 这里声明为 <see cref="AutomationControlType.List"/> 并用 <c>ItemStatus</c> 报出当前选中项序号。
    /// </summary>
    internal sealed class FluentCoverViewAutomationPeer : FrameworkElementAutomationPeer
    {
        private readonly FluentCoverView _owner;

        /// <summary>构造对等体。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentCoverViewAutomationPeer(FluentCoverView owner)
            : base(owner)
        {
            _owner = owner;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.List;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentCoverView";
        }

        /// <inheritdoc />
        protected override string GetItemTypeCore()
        {
            return "cover view";
        }

        /// <inheritdoc />
        protected override string GetItemStatusCore()
        {
            int index = _owner.SelectedIndex + 1;
            return FluentAutomationPeers.Format(index) + " / " + FluentAutomationPeers.Format(_owner.ItemCount);
        }
    }

    /// <summary>
    /// <see cref="FluentCoverFlow"/> 的自动化对等体，语义与 <see cref="FluentCoverViewAutomationPeer"/> 一致。
    /// </summary>
    internal sealed class FluentCoverFlowAutomationPeer : FrameworkElementAutomationPeer
    {
        private readonly FluentCoverFlow _owner;

        /// <summary>构造对等体。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentCoverFlowAutomationPeer(FluentCoverFlow owner)
            : base(owner)
        {
            _owner = owner;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.List;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentCoverFlow";
        }

        /// <inheritdoc />
        protected override string GetItemTypeCore()
        {
            return "cover flow";
        }

        /// <inheritdoc />
        protected override string GetItemStatusCore()
        {
            int index = _owner.SelectedIndex + 1;
            return FluentAutomationPeers.Format(index) + " / " + FluentAutomationPeers.Format(_owner.ItemCount);
        }
    }

    /// <summary>
    /// <see cref="FluentRibbon"/> 的自动化对等体：控件类型取 <see cref="AutomationControlType.Tab"/>，
    /// 页签头与命令按钮是真实的 <c>ButtonBase</c>，子对等体由 WPF 生成。
    /// </summary>
    internal sealed class FluentRibbonAutomationPeer : FrameworkElementAutomationPeer
    {
        private readonly FluentRibbon _owner;

        /// <summary>构造对等体。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentRibbonAutomationPeer(FluentRibbon owner)
            : base(owner)
        {
            _owner = owner;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Tab;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentRibbon";
        }

        /// <inheritdoc />
        protected override string GetItemStatusCore()
        {
            return FluentAutomationPeers.Format(_owner.SelectedIndex + 1) + " / " +
                FluentAutomationPeers.Format(_owner.Tabs.Count);
        }
    }

    /// <summary>
    /// <see cref="FluentPropertyGrid"/> 的自动化对等体：控件类型取 <see cref="AutomationControlType.Table"/>，
    /// 行由内部 <c>ItemsControl</c> 生成，标签与编辑器因此保持原生可读性。
    /// </summary>
    internal sealed class FluentPropertyGridAutomationPeer : FrameworkElementAutomationPeer
    {
        private readonly FluentPropertyGrid _owner;

        /// <summary>构造对等体。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentPropertyGridAutomationPeer(FluentPropertyGrid owner)
            : base(owner)
        {
            _owner = owner;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Table;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentPropertyGrid";
        }

        /// <inheritdoc />
        protected override string GetItemStatusCore()
        {
            return FluentAutomationPeers.Format(_owner.RowCount);
        }
    }

    /// <summary>
    /// <see cref="FluentLogView"/> 的自动化对等体：行全部自绘，读屏拿不到条目子树，
    /// 因此声明成 <see cref="AutomationControlType.List"/>，用 <c>ItemStatus</c> 报「筛出多少 / 常驻多少」，
    /// 用 <c>HelpText</c> 报当前状态行。
    /// </summary>
    internal sealed class FluentLogViewAutomationPeer : FrameworkElementAutomationPeer
    {
        private readonly FluentLogView _owner;

        /// <summary>构造对等体。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentLogViewAutomationPeer(FluentLogView owner)
            : base(owner)
        {
            _owner = owner;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.List;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentLogView";
        }

        /// <inheritdoc />
        protected override string GetItemStatusCore()
        {
            return FluentAutomationPeers.Format(_owner.VisibleCount) + " / " + FluentAutomationPeers.Format(_owner.TotalCount);
        }

        /// <inheritdoc />
        protected override string GetHelpTextCore()
        {
            return _owner.StatusTextForPeer;
        }
    }

    /// <summary>
    /// <see cref="FluentConsole"/> 的自动化对等体：与日志视图同一口径，声明
    /// <see cref="AutomationControlType.List"/>，用 <c>ItemStatus</c> 报行数，用 <c>HelpText</c> 报状态行。
    /// </summary>
    internal sealed class FluentConsoleAutomationPeer : FrameworkElementAutomationPeer
    {
        private readonly FluentConsole _owner;

        /// <summary>构造对等体。</summary>
        /// <param name="owner">宿主控件。</param>
        internal FluentConsoleAutomationPeer(FluentConsole owner)
            : base(owner)
        {
            _owner = owner;
        }

        /// <inheritdoc />
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.List;
        }

        /// <inheritdoc />
        protected override string GetClassNameCore()
        {
            return "FluentConsole";
        }

        /// <inheritdoc />
        protected override string GetItemStatusCore()
        {
            return FluentAutomationPeers.Format(_owner.LineCount);
        }

        /// <inheritdoc />
        protected override string GetHelpTextCore()
        {
            return _owner.StatusTextForPeer;
        }
    }
}
