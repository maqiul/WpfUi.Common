using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 子项某条边在 <see cref="FluentRelativePanel"/> 里的归属，对应 WinformUi 的
    /// <c>FluentRelativeAnchor</c>。Start 指参照的左侧 / 上侧，End 指右侧 / 下侧（按正在求解的轴取）。
    /// </summary>
    public enum FluentRelativeAnchor
    {
        /// <summary>不约束：这条边跟着另一条边，或交由子项自己的尺寸决定。</summary>
        None = 0,

        /// <summary>面板的近端：水平轴为左边，垂直轴为上边。</summary>
        PanelStart = 1,

        /// <summary>面板的远端：水平轴为右边，垂直轴为下边。</summary>
        PanelEnd = 2,

        /// <summary>参照兄弟项的左边 / 上边。</summary>
        TargetStart = 3,

        /// <summary>参照兄弟项的右边 / 下边。</summary>
        TargetEnd = 4,

        /// <summary>参照兄弟项的中线，没有参照时取面板中线。</summary>
        Center = 5
    }

    /// <summary>
    /// 一个子项在 <see cref="FluentRelativePanel"/> 里的四条边约束，对应 WinformUi 的
    /// <c>FluentRelativePlacement</c>。钉一条边 → 子项保持自身尺寸；钉住同一轴的两条边 → 子项被拉开填满；
    /// 把边钉到兄弟项上 → 每次缩放都跟着兄弟项走。<see cref="RightOf(UIElement)"/>、
    /// <see cref="BetweenVertical(UIElement,UIElement)"/> 这类快捷方法覆盖常用关系。
    /// <para>
    /// 蓝本映射说明：本类从 WinForms 的普通类改为 <see cref="DependencyObject"/>，每个约束都是一条依赖属性，
    /// 改了值面板自动重排（蓝本靠内部 <c>Action</c> 回调）；蓝本的
    /// <c>[TypeConverter(typeof(ReferenceConverter))]</c> 与 <c>ExpandableObjectConverter</c> 是
    /// WinForms 设计器专用，WPF 里改用属性元素语法书写（见 <see cref="FluentRelativePanel"/> 的类说明），
    /// 兄弟项引用用 <c>{x:Reference name}</c> 或绑定给出。
    /// </para>
    /// </summary>
    [Description("Fluent 相对布局中单个子项的四条边约束。")]
    public sealed class FluentRelativePlacement : DependencyObject
    {
        /// <summary>所有 Target 锚点默认指向的兄弟项，边级参照为空时的兜底，默认 null。</summary>
        [Category("Fluent UI")]
        [Description("该子项测量时所依据的兄弟项。")]
        public static readonly DependencyProperty TargetProperty = DependencyProperty.Register(
            "Target",
            typeof(UIElement),
            typeof(FluentRelativePlacement),
            new PropertyMetadata(null, OnConstraintChanged));

        /// <summary>所有 Target 锚点默认指向的兄弟项。</summary>
        public UIElement Target
        {
            get { return GetValue(TargetProperty) as UIElement; }
            set { SetValue(TargetProperty, value); }
        }

        /// <summary>左边的归属，默认 <see cref="FluentRelativeAnchor.PanelStart"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentRelativeAnchor.PanelStart)]
        [Description("左边的归属。")]
        public static readonly DependencyProperty LeftProperty = DependencyProperty.Register(
            "Left",
            typeof(FluentRelativeAnchor),
            typeof(FluentRelativePlacement),
            new PropertyMetadata(FluentRelativeAnchor.PanelStart, OnConstraintChanged));

        /// <summary>左边的归属。</summary>
        public FluentRelativeAnchor Left
        {
            get { return (FluentRelativeAnchor)GetValue(LeftProperty); }
            set { SetValue(LeftProperty, value); }
        }

        /// <summary>右边的归属，默认 <see cref="FluentRelativeAnchor.None"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentRelativeAnchor.None)]
        [Description("右边的归属。")]
        public static readonly DependencyProperty RightProperty = DependencyProperty.Register(
            "Right",
            typeof(FluentRelativeAnchor),
            typeof(FluentRelativePlacement),
            new PropertyMetadata(FluentRelativeAnchor.None, OnConstraintChanged));

        /// <summary>右边的归属。</summary>
        public FluentRelativeAnchor Right
        {
            get { return (FluentRelativeAnchor)GetValue(RightProperty); }
            set { SetValue(RightProperty, value); }
        }

        /// <summary>上边的归属，默认 <see cref="FluentRelativeAnchor.PanelStart"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentRelativeAnchor.PanelStart)]
        [Description("上边的归属。")]
        public static readonly DependencyProperty TopProperty = DependencyProperty.Register(
            "Top",
            typeof(FluentRelativeAnchor),
            typeof(FluentRelativePlacement),
            new PropertyMetadata(FluentRelativeAnchor.PanelStart, OnConstraintChanged));

        /// <summary>上边的归属。</summary>
        public FluentRelativeAnchor Top
        {
            get { return (FluentRelativeAnchor)GetValue(TopProperty); }
            set { SetValue(TopProperty, value); }
        }

        /// <summary>下边的归属，默认 <see cref="FluentRelativeAnchor.None"/>。</summary>
        [Category("Fluent UI")]
        [DefaultValue(FluentRelativeAnchor.None)]
        [Description("下边的归属。")]
        public static readonly DependencyProperty BottomProperty = DependencyProperty.Register(
            "Bottom",
            typeof(FluentRelativeAnchor),
            typeof(FluentRelativePlacement),
            new PropertyMetadata(FluentRelativeAnchor.None, OnConstraintChanged));

        /// <summary>下边的归属。</summary>
        public FluentRelativeAnchor Bottom
        {
            get { return (FluentRelativeAnchor)GetValue(BottomProperty); }
            set { SetValue(BottomProperty, value); }
        }

        /// <summary>左边专属的参照兄弟项，用于把子项夹在两个兄弟项之间；优先于 <see cref="Target"/>。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty LeftTargetProperty = DependencyProperty.Register(
            "LeftTarget",
            typeof(UIElement),
            typeof(FluentRelativePlacement),
            new PropertyMetadata(null, OnConstraintChanged));

        /// <summary>左边专属的参照兄弟项。</summary>
        public UIElement LeftTarget
        {
            get { return GetValue(LeftTargetProperty) as UIElement; }
            set { SetValue(LeftTargetProperty, value); }
        }

        /// <summary>右边专属的参照兄弟项；优先于 <see cref="Target"/>。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty RightTargetProperty = DependencyProperty.Register(
            "RightTarget",
            typeof(UIElement),
            typeof(FluentRelativePlacement),
            new PropertyMetadata(null, OnConstraintChanged));

        /// <summary>右边专属的参照兄弟项。</summary>
        public UIElement RightTarget
        {
            get { return GetValue(RightTargetProperty) as UIElement; }
            set { SetValue(RightTargetProperty, value); }
        }

        /// <summary>上边专属的参照兄弟项；优先于 <see cref="Target"/>。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty TopTargetProperty = DependencyProperty.Register(
            "TopTarget",
            typeof(UIElement),
            typeof(FluentRelativePlacement),
            new PropertyMetadata(null, OnConstraintChanged));

        /// <summary>上边专属的参照兄弟项。</summary>
        public UIElement TopTarget
        {
            get { return GetValue(TopTargetProperty) as UIElement; }
            set { SetValue(TopTargetProperty, value); }
        }

        /// <summary>下边专属的参照兄弟项；优先于 <see cref="Target"/>。</summary>
        [Browsable(false)]
        public static readonly DependencyProperty BottomTargetProperty = DependencyProperty.Register(
            "BottomTarget",
            typeof(UIElement),
            typeof(FluentRelativePlacement),
            new PropertyMetadata(null, OnConstraintChanged));

        /// <summary>下边专属的参照兄弟项。</summary>
        public UIElement BottomTarget
        {
            get { return GetValue(BottomTargetProperty) as UIElement; }
            set { SetValue(BottomTargetProperty, value); }
        }

        /// <summary>水平两轴是否被钉住两端（即被拉开填满，而不是保持自身宽度）。</summary>
        [Browsable(false)]
        [Description("水平方向是否被两端钉住而拉伸。")]
        public bool StretchesHorizontally
        {
            get { return Stretches(Left, Right); }
        }

        /// <summary>垂直方向是否被两端钉住而拉伸。</summary>
        [Browsable(false)]
        [Description("垂直方向是否被两端钉住而拉伸。")]
        public bool StretchesVertically
        {
            get { return Stretches(Top, Bottom); }
        }

        /// <summary>宿主面板，改约束时由它接收失效通知；未挂到面板上时为空。</summary>
        private FluentRelativePanel _owner;

        /// <summary>创建一份使用面板默认约束（左 / 上贴近端，右 / 下不约束）的约束对象。</summary>
        public FluentRelativePlacement()
        {
        }

        /// <summary>位于 <paramref name="neighbor"/> 右侧：左边钉到它的右端，右边放开。</summary>
        /// <param name="neighbor">参照兄弟项。</param>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement RightOf(UIElement neighbor)
        {
            Target = neighbor;
            Left = FluentRelativeAnchor.TargetEnd;
            Right = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>位于 <paramref name="neighbor"/> 左侧：右边钉到它的左端，左边放开。</summary>
        /// <param name="neighbor">参照兄弟项。</param>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement LeftOf(UIElement neighbor)
        {
            Target = neighbor;
            Right = FluentRelativeAnchor.TargetStart;
            Left = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>位于 <paramref name="neighbor"/> 下方：上边钉到它的下端，下边放开。</summary>
        /// <param name="neighbor">参照兄弟项。</param>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement Below(UIElement neighbor)
        {
            Target = neighbor;
            Top = FluentRelativeAnchor.TargetEnd;
            Bottom = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>位于 <paramref name="neighbor"/> 上方：下边钉到它的上端，上边放开。</summary>
        /// <param name="neighbor">参照兄弟项。</param>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement Above(UIElement neighbor)
        {
            Target = neighbor;
            Bottom = FluentRelativeAnchor.TargetStart;
            Top = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>与 <paramref name="neighbor"/> 共享左边。</summary>
        /// <param name="neighbor">参照兄弟项。</param>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement AlignLeftWith(UIElement neighbor)
        {
            Target = neighbor;
            Left = FluentRelativeAnchor.TargetStart;
            return this;
        }

        /// <summary>与 <paramref name="neighbor"/> 共享上边。</summary>
        /// <param name="neighbor">参照兄弟项。</param>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement AlignTopWith(UIElement neighbor)
        {
            Target = neighbor;
            Top = FluentRelativeAnchor.TargetStart;
            return this;
        }

        /// <summary>与 <paramref name="neighbor"/> 共享右边，并放开左边。</summary>
        /// <param name="neighbor">参照兄弟项。</param>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement AlignRightWith(UIElement neighbor)
        {
            Target = neighbor;
            Right = FluentRelativeAnchor.TargetEnd;
            Left = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>与 <paramref name="neighbor"/> 共享下边，并放开上边。</summary>
        /// <param name="neighbor">参照兄弟项。</param>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement AlignBottomWith(UIElement neighbor)
        {
            Target = neighbor;
            Bottom = FluentRelativeAnchor.TargetEnd;
            Top = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>在 <paramref name="neighbor"/> 上居中（不给参照时相对面板居中）。</summary>
        /// <param name="neighbor">参照兄弟项，可为 null。</param>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement CenterOn(UIElement neighbor)
        {
            Target = neighbor;
            Left = FluentRelativeAnchor.Center;
            Right = FluentRelativeAnchor.None;
            Top = FluentRelativeAnchor.Center;
            Bottom = FluentRelativeAnchor.None;
            return this;
        }

        /// <summary>钉到面板右端，宽度留给子项自己。</summary>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement PinRight()
        {
            Left = FluentRelativeAnchor.None;
            Right = FluentRelativeAnchor.PanelEnd;
            return this;
        }

        /// <summary>钉到面板下端，高度留给子项自己。</summary>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement PinBottom()
        {
            Top = FluentRelativeAnchor.None;
            Bottom = FluentRelativeAnchor.PanelEnd;
            return this;
        }

        /// <summary>从面板左边拉到右边（水平填满）。</summary>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement DockWidth()
        {
            Left = FluentRelativeAnchor.PanelStart;
            Right = FluentRelativeAnchor.PanelEnd;
            return this;
        }

        /// <summary>从面板上边拉到下边（垂直填满）。</summary>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement DockHeight()
        {
            Top = FluentRelativeAnchor.PanelStart;
            Bottom = FluentRelativeAnchor.PanelEnd;
            return this;
        }

        /// <summary>两个轴都填满面板。</summary>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement Fill()
        {
            DockWidth();
            DockHeight();
            return this;
        }

        /// <summary>从 <paramref name="start"/> 的远端一直拉到面板远端。</summary>
        /// <param name="start">起点兄弟项。</param>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement FillsFrom(UIElement start)
        {
            Target = start;
            Left = FluentRelativeAnchor.TargetEnd;
            Right = FluentRelativeAnchor.PanelEnd;
            return this;
        }

        /// <summary>水平方向从 <paramref name="start"/> 夹到 <paramref name="end"/>。</summary>
        /// <param name="start">左侧兄弟项。</param>
        /// <param name="end">右侧兄弟项。</param>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement BetweenHorizontal(UIElement start, UIElement end)
        {
            LeftTarget = start;
            Left = FluentRelativeAnchor.TargetEnd;
            RightTarget = end;
            Right = FluentRelativeAnchor.TargetStart;
            return this;
        }

        /// <summary>垂直方向从 <paramref name="above"/> 夹到 <paramref name="below"/>。</summary>
        /// <param name="above">上方兄弟项。</param>
        /// <param name="below">下方兄弟项。</param>
        /// <returns>自身，便于链式书写。</returns>
        public FluentRelativePlacement BetweenVertical(UIElement above, UIElement below)
        {
            TopTarget = above;
            Top = FluentRelativeAnchor.TargetEnd;
            BottomTarget = below;
            Bottom = FluentRelativeAnchor.TargetStart;
            return this;
        }

        /// <summary>本条边实际参照的兄弟项，边级参照为空时回落到 <see cref="Target"/>。</summary>
        /// <param name="horizontal">求解的是水平轴还是垂直轴。</param>
        /// <param name="startEdge">求解的是近端边还是远端边。</param>
        /// <param name="anchor">该边的归属。</param>
        /// <returns>参照兄弟项，不需要参照时返回 null。</returns>
        internal UIElement ResolveTarget(bool horizontal, bool startEdge, FluentRelativeAnchor anchor)
        {
            if (anchor != FluentRelativeAnchor.TargetStart && anchor != FluentRelativeAnchor.TargetEnd
                && anchor != FluentRelativeAnchor.Center)
            {
                return null;
            }

            UIElement edge = EdgeTarget(horizontal, startEdge);
            return edge ?? Target;
        }

        /// <summary>宿主面板：由 <see cref="FluentRelativePanel"/> 在挂接 / 摘除时写入。</summary>
        internal FluentRelativePanel Owner
        {
            get { return _owner; }
            set { _owner = value; }
        }

        private UIElement EdgeTarget(bool horizontal, bool startEdge)
        {
            if (horizontal)
            {
                return startEdge ? LeftTarget : RightTarget;
            }

            return startEdge ? TopTarget : BottomTarget;
        }

        private static bool Stretches(FluentRelativeAnchor start, FluentRelativeAnchor end)
        {
            return start != FluentRelativeAnchor.None && end != FluentRelativeAnchor.None
                && start != FluentRelativeAnchor.Center && end != FluentRelativeAnchor.Center;
        }

        private static void OnConstraintChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentRelativePlacement placement = (FluentRelativePlacement)d;
            FluentRelativePanel owner = placement.Owner;
            if (owner != null)
            {
                owner.InvalidateMeasureForPlacement();
            }
        }

        /// <summary>调试用：把四条边的归属打印成人能读的形式（与蓝本 <c>ToString</c> 同款）。</summary>
        public override string ToString()
        {
            return "left " + Left + ", right " + Right + ", top " + Top + ", bottom " + Bottom;
        }
    }

    /// <summary>
    /// 锚定式相对布局面板：每个子项说明自己的边属于哪里（贴面板、贴兄弟项、或填满两者之间的空隙）
    /// 而不是一对坐标，对应 WinformUi 的 <c>FluentRelativePanel</c> + <c>FluentRelativePlacement</c>。
    /// 表单行、带一个被拉宽的搜索框的工具栏、带页眉 / 正文 / 钉底页脚的卡片，用它都不用每次缩放重算坐标。
    /// <para>
    /// 两条等价的使用路径：
    /// <list type="bullet">
    /// <item><description>代码路径（蓝本原样）：
    /// <c>panel.GetPlacement(a).DockWidth(); panel.GetPlacement(b).RightOf(a).PinRight();</c></description></item>
    /// <item><description>XAML 路径（UWP <c>RelativePanel</c> 风格，本库补的）：
    /// <c>&lt;Button x:Name="ok" ui:FluentRelativePanel.AlignRightWithPanel="True"/&gt;</c>、
    /// <c>&lt;TextBox ui:FluentRelativePanel.LeftOf="{x:Reference ok}" ui:FluentRelativePanel.AlignLeftWithPanel="True"/&gt;</c>。
    /// 可用附加属性：<see cref="LeftOfProperty"/>、<see cref="RightOfProperty"/>、<see cref="AboveProperty"/>、
    /// <see cref="BelowProperty"/>、<see cref="AlignLeftWithProperty"/>、<see cref="AlignRightWithProperty"/>、
    /// <see cref="AlignTopWithProperty"/>、<see cref="AlignBottomWithProperty"/>、
    /// <see cref="CenterHorizontalProperty"/>、<see cref="CenterVerticalProperty"/>，
    /// 以及整份约束对象 <see cref="ChildPlacementProperty"/>。
    /// 附加属性与 <see cref="ChildPlacementProperty"/> 同时出现时以后者为准。</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// 蓝本映射说明：WinForms 的 <c>Margin</c> 与 WPF 的 <c>Margin</c> 语义一致，但这里以「视觉边框」为锚点，
    /// 子项自己的 <c>Margin</c> 就是它与参照之间的间隙（不再另设 gap 属性）；
    /// <c>Padding</c> 由 <see cref="FluentLayoutPanel.Padding"/> 提供（蓝本默认 8，这里默认 0 以便嵌进卡片）；
    /// <c>AutoScroll</c> 换成外层 <see cref="FluentScrollViewer"/>；<c>RightToLeft</c> 交给
    /// <see cref="FrameworkElement.FlowDirection"/>。面板无约束时，钉到面板远端的边会退化为「不约束」，
    /// 以免把无穷大报成期望尺寸。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 锚定式相对布局面板，支持兄弟项参照与两端拉伸。")]
    public class FluentRelativePanel : FluentLayoutPanel
    {
        /// <summary>不可用的边坐标哨兵值。</summary>
        private const double Unset = double.NaN;

        /// <summary>整份子项约束（对应蓝本的 <c>Placement</c>），XAML 里可用属性元素语法书写。</summary>
        [Category("Fluent UI")]
        [Description("该子项的整份边约束对象；设置后覆盖同名快捷附加属性。")]
        public static readonly DependencyProperty ChildPlacementProperty = DependencyProperty.RegisterAttached(
            "ChildPlacement",
            typeof(FluentRelativePlacement),
            typeof(FluentRelativePanel),
            new PropertyMetadata(null, OnChildPlacementChanged));

        /// <summary>读取子项的约束对象。</summary>
        /// <param name="element">目标子项。</param>
        /// <returns>约束对象，未设置返回 null。</returns>
        public static FluentRelativePlacement GetChildPlacement(DependencyObject element)
        {
            return element.GetValue(ChildPlacementProperty) as FluentRelativePlacement;
        }

        /// <summary>设置子项的约束对象。</summary>
        /// <param name="element">目标子项。</param>
        /// <param name="value">约束对象。</param>
        public static void SetChildPlacement(DependencyObject element, FluentRelativePlacement value)
        {
            element.SetValue(ChildPlacementProperty, value);
        }

        /// <summary>把子项放在参照子项的左侧（右边贴参照的左边）。</summary>
        [Category("Fluent UI")]
        [Description("子项位于参照子项左侧。")]
        public static readonly DependencyProperty LeftOfProperty = DependencyProperty.RegisterAttached(
            "LeftOf", typeof(UIElement), typeof(FluentRelativePanel), new PropertyMetadata(null, OnRelationshipChanged));

        /// <summary>读取「位于谁左侧」的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <returns>参照子项。</returns>
        public static UIElement GetLeftOf(DependencyObject element)
        {
            return element.GetValue(LeftOfProperty) as UIElement;
        }

        /// <summary>设置「位于谁左侧」的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <param name="value">参照子项。</param>
        public static void SetLeftOf(DependencyObject element, UIElement value)
        {
            element.SetValue(LeftOfProperty, value);
        }

        /// <summary>把子项放在参照子项的右侧（左边贴参照的右边）。</summary>
        [Category("Fluent UI")]
        [Description("子项位于参照子项右侧。")]
        public static readonly DependencyProperty RightOfProperty = DependencyProperty.RegisterAttached(
            "RightOf", typeof(UIElement), typeof(FluentRelativePanel), new PropertyMetadata(null, OnRelationshipChanged));

        /// <summary>读取「位于谁右侧」的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <returns>参照子项。</returns>
        public static UIElement GetRightOf(DependencyObject element)
        {
            return element.GetValue(RightOfProperty) as UIElement;
        }

        /// <summary>设置「位于谁右侧」的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <param name="value">参照子项。</param>
        public static void SetRightOf(DependencyObject element, UIElement value)
        {
            element.SetValue(RightOfProperty, value);
        }

        /// <summary>把子项放在参照子项上方（下边贴参照的上边）。</summary>
        [Category("Fluent UI")]
        [Description("子项位于参照子项上方。")]
        public static readonly DependencyProperty AboveProperty = DependencyProperty.RegisterAttached(
            "Above", typeof(UIElement), typeof(FluentRelativePanel), new PropertyMetadata(null, OnRelationshipChanged));

        /// <summary>读取「位于谁上方」的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <returns>参照子项。</returns>
        public static UIElement GetAbove(DependencyObject element)
        {
            return element.GetValue(AboveProperty) as UIElement;
        }

        /// <summary>设置「位于谁上方」的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <param name="value">参照子项。</param>
        public static void SetAbove(DependencyObject element, UIElement value)
        {
            element.SetValue(AboveProperty, value);
        }

        /// <summary>把子项放在参照子项下方（上边贴参照的下边）。</summary>
        [Category("Fluent UI")]
        [Description("子项位于参照子项下方。")]
        public static readonly DependencyProperty BelowProperty = DependencyProperty.RegisterAttached(
            "Below", typeof(UIElement), typeof(FluentRelativePanel), new PropertyMetadata(null, OnRelationshipChanged));

        /// <summary>读取「位于谁下方」的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <returns>参照子项。</returns>
        public static UIElement GetBelow(DependencyObject element)
        {
            return element.GetValue(BelowProperty) as UIElement;
        }

        /// <summary>设置「位于谁下方」的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <param name="value">参照子项。</param>
        public static void SetBelow(DependencyObject element, UIElement value)
        {
            element.SetValue(BelowProperty, value);
        }

        /// <summary>与参照子项共享左边。</summary>
        [Category("Fluent UI")]
        [Description("与参照子项共享左边。")]
        public static readonly DependencyProperty AlignLeftWithProperty = DependencyProperty.RegisterAttached(
            "AlignLeftWith", typeof(UIElement), typeof(FluentRelativePanel), new PropertyMetadata(null, OnRelationshipChanged));

        /// <summary>读取左边对齐的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <returns>参照子项。</returns>
        public static UIElement GetAlignLeftWith(DependencyObject element)
        {
            return element.GetValue(AlignLeftWithProperty) as UIElement;
        }

        /// <summary>设置左边对齐的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <param name="value">参照子项。</param>
        public static void SetAlignLeftWith(DependencyObject element, UIElement value)
        {
            element.SetValue(AlignLeftWithProperty, value);
        }

        /// <summary>与参照子项共享右边。</summary>
        [Category("Fluent UI")]
        [Description("与参照子项共享右边。")]
        public static readonly DependencyProperty AlignRightWithProperty = DependencyProperty.RegisterAttached(
            "AlignRightWith", typeof(UIElement), typeof(FluentRelativePanel), new PropertyMetadata(null, OnRelationshipChanged));

        /// <summary>读取右边对齐的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <returns>参照子项。</returns>
        public static UIElement GetAlignRightWith(DependencyObject element)
        {
            return element.GetValue(AlignRightWithProperty) as UIElement;
        }

        /// <summary>设置右边对齐的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <param name="value">参照子项。</param>
        public static void SetAlignRightWith(DependencyObject element, UIElement value)
        {
            element.SetValue(AlignRightWithProperty, value);
        }

        /// <summary>与参照子项共享上边。</summary>
        [Category("Fluent UI")]
        [Description("与参照子项共享上边。")]
        public static readonly DependencyProperty AlignTopWithProperty = DependencyProperty.RegisterAttached(
            "AlignTopWith", typeof(UIElement), typeof(FluentRelativePanel), new PropertyMetadata(null, OnRelationshipChanged));

        /// <summary>读取上边对齐的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <returns>参照子项。</returns>
        public static UIElement GetAlignTopWith(DependencyObject element)
        {
            return element.GetValue(AlignTopWithProperty) as UIElement;
        }

        /// <summary>设置上边对齐的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <param name="value">参照子项。</param>
        public static void SetAlignTopWith(DependencyObject element, UIElement value)
        {
            element.SetValue(AlignTopWithProperty, value);
        }

        /// <summary>与参照子项共享下边。</summary>
        [Category("Fluent UI")]
        [Description("与参照子项共享下边。")]
        public static readonly DependencyProperty AlignBottomWithProperty = DependencyProperty.RegisterAttached(
            "AlignBottomWith", typeof(UIElement), typeof(FluentRelativePanel), new PropertyMetadata(null, OnRelationshipChanged));

        /// <summary>读取下边对齐的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <returns>参照子项。</returns>
        public static UIElement GetAlignBottomWith(DependencyObject element)
        {
            return element.GetValue(AlignBottomWithProperty) as UIElement;
        }

        /// <summary>设置下边对齐的参照子项。</summary>
        /// <param name="element">目标子项。</param>
        /// <param name="value">参照子项。</param>
        public static void SetAlignBottomWith(DependencyObject element, UIElement value)
        {
            element.SetValue(AlignBottomWithProperty, value);
        }

        /// <summary>水平方向在面板内容区内居中。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("水平方向在面板内居中。")]
        public static readonly DependencyProperty CenterHorizontalProperty = DependencyProperty.RegisterAttached(
            "CenterHorizontal", typeof(bool), typeof(FluentRelativePanel), new PropertyMetadata(false, OnRelationshipChanged));

        /// <summary>读取水平居中开关。</summary>
        /// <param name="element">目标子项。</param>
        /// <returns>是否水平居中。</returns>
        public static bool GetCenterHorizontal(DependencyObject element)
        {
            return (bool)element.GetValue(CenterHorizontalProperty);
        }

        /// <summary>设置水平居中开关。</summary>
        /// <param name="element">目标子项。</param>
        /// <param name="value">是否水平居中。</param>
        public static void SetCenterHorizontal(DependencyObject element, bool value)
        {
            element.SetValue(CenterHorizontalProperty, value);
        }

        /// <summary>垂直方向在面板内容区内居中。</summary>
        [Category("Fluent UI")]
        [DefaultValue(false)]
        [Description("垂直方向在面板内居中。")]
        public static readonly DependencyProperty CenterVerticalProperty = DependencyProperty.RegisterAttached(
            "CenterVertical", typeof(bool), typeof(FluentRelativePanel), new PropertyMetadata(false, OnRelationshipChanged));

        /// <summary>读取垂直居中开关。</summary>
        /// <param name="element">目标子项。</param>
        /// <returns>是否垂直居中。</returns>
        public static bool GetCenterVertical(DependencyObject element)
        {
            return (bool)element.GetValue(CenterVerticalProperty);
        }

        /// <summary>设置垂直居中开关。</summary>
        /// <param name="element">目标子项。</param>
        /// <param name="value">是否垂直居中。</param>
        public static void SetCenterVertical(DependencyObject element, bool value)
        {
            element.SetValue(CenterVerticalProperty, value);
        }

        /// <summary>已摆放子项的视觉矩形（内容区坐标），求解过程按依赖顺序填充。</summary>
        private readonly Dictionary<UIElement, Rect> _boxes = new Dictionary<UIElement, Rect>();

        /// <summary>本轮待办：还在等兄弟项先摆好的子项。</summary>
        private readonly List<UIElement> _pending = new List<UIElement>();

        /// <summary>与 <see cref="_pending"/> 平行的子项下标，避免每轮回头查下标。</summary>
        private readonly List<int> _pendingSlots = new List<int>();

        /// <summary>与子项下标对应的摆放矩形（内容区坐标，含子项外边距），Measure 算好给 Arrange 用。</summary>
        private readonly List<Rect> _rects = new List<Rect>();

        /// <summary>取子项的约束，第一次用时按面板默认值建一份并挂上（对应蓝本的 <c>GetPlacement</c>）。</summary>
        /// <param name="child">目标子项。</param>
        /// <returns>该子项的约束对象，可直接链式修改。</returns>
        public FluentRelativePlacement GetPlacement(UIElement child)
        {
            if (child == null)
            {
                throw new ArgumentNullException("child");
            }

            FluentRelativePlacement placement = GetChildPlacement(child);
            if (placement == null)
            {
                placement = new FluentRelativePlacement();
                SetChildPlacement(child, placement);
            }

            return placement;
        }

        /// <summary>替换子项的约束，传 null 恢复默认（对应蓝本的 <c>SetPlacement</c>）。</summary>
        /// <param name="child">目标子项。</param>
        /// <param name="placement">新约束，null 表示清除。</param>
        public void SetPlacement(UIElement child, FluentRelativePlacement placement)
        {
            if (child == null)
            {
                throw new ArgumentNullException("child");
            }

            if (placement == null)
            {
                ClearPlacement(child);
                return;
            }

            SetChildPlacement(child, placement);
            InvalidateMeasure();
        }

        /// <summary>忘掉某个子项的约束，供「换父不销毁」的代码使用（对应蓝本的 <c>ClearPlacement</c>）。</summary>
        /// <param name="child">目标子项。</param>
        public void ClearPlacement(UIElement child)
        {
            if (child == null)
            {
                return;
            }

            FluentRelativePlacement placement = GetChildPlacement(child);
            if (placement != null && ReferenceEquals(placement.Owner, this))
            {
                placement.Owner = null;
            }

            child.ClearValue(ChildPlacementProperty);
            InvalidateMeasure();
        }

        /// <summary>逐子项求解两条轴，依赖未就绪的先排队，最后把包围盒作为有限的期望尺寸报出。</summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            UIElementCollection children = InternalChildren;
            Size area = ContentArea(availableSize);
            Size constraint = new Size(
                IsBounded(area.Width) ? area.Width : double.PositiveInfinity,
                IsBounded(area.Height) ? area.Height : double.PositiveInfinity);

            for (int i = 0; i < children.Count; i++)
            {
                MeasureChild(children[i], constraint);
            }

            Solve(children, area);

            double right = 0;
            double bottom = 0;
            for (int i = 0; i < _rects.Count; i++)
            {
                Rect rect = _rects[i];
                right = Math.Max(right, rect.Right);
                bottom = Math.Max(bottom, rect.Bottom);
            }

            return new Size(
                NonNegative(right) + Padding.Left + Padding.Right,
                NonNegative(bottom) + Padding.Top + Padding.Bottom);
        }

        /// <summary>按最终尺寸再解一次（钉到面板远端的边这时才真正吃满），然后摆放。</summary>
        protected override Size ArrangeOverride(Size finalSize)
        {
            UIElementCollection children = InternalChildren;
            Size area = ContentArea(finalSize);
            Point origin = ContentOrigin;

            Solve(children, area);

            for (int i = 0; i < children.Count; i++)
            {
                UIElement child = children[i];
                if (i >= _rects.Count)
                {
                    child.Arrange(new Rect(origin.X, origin.Y, 0, 0));
                    continue;
                }

                Rect rect = _rects[i];
                child.Arrange(new Rect(origin.X + rect.X, origin.Y + rect.Y, rect.Width, rect.Height));
            }

            ApplySurfaceClip(finalSize);
            return finalSize;
        }

        /// <summary>由 <see cref="FluentRelativePlacement"/> 的依赖属性回调触发：约束变了，重排。</summary>
        internal void InvalidateMeasureForPlacement()
        {
            InvalidateMeasure();
        }

        /// <summary>
        /// 求解全部子项，回填 <see cref="_rects"/>（含子项外边距的排版框）。
        /// 参照了兄弟项的子项要等那个兄弟项先摆好，蓝本同样是「多轮重试 + 死循环兜底」。
        /// </summary>
        private void Solve(UIElementCollection children, Size area)
        {
            int count = children.Count;
            _boxes.Clear();
            _rects.Clear();
            for (int i = 0; i < count; i++)
            {
                _rects.Add(new Rect(0, 0, 0, 0));
            }

            if (count == 0)
            {
                return;
            }

            _pending.Clear();
            _pendingSlots.Clear();
            for (int i = 0; i < count; i++)
            {
                Queue(children[i], i, area);
            }

            // 依赖兄弟项的子项要等那个兄弟项先摆好，一轮解不完就再来一轮，直到不再有进展
            for (int pass = 0; pass < count && _pending.Count > 0; pass++)
            {
                int waiting = _pending.Count;
                for (int i = 0; i < waiting; i++)
                {
                    Queue(_pending[i], _pendingSlots[i], area);
                }

                if (_pending.Count == waiting)
                {
                    break;
                }
            }

            ParkPending(children);
        }

        /// <summary>
        /// 兜底：成环、或参照了一个已经不在面板上的兄弟项时，把还没解出的子项钉在内容区原点，
        /// 尺寸用它自己量到的值（蓝本同一段是「park it at the origin」）。
        /// </summary>
        private void ParkPending(UIElementCollection children)
        {
            for (int i = 0; i < _pending.Count; i++)
            {
                UIElement child = _pending[i];
                int slot = _pendingSlots[i];
                if (slot < 0 || slot >= _rects.Count || !ReferenceEquals(children[slot], child))
                {
                    continue;
                }

                Thickness margin = ChildMargin(child);
                Size desired = child.DesiredSize;
                _rects[slot] = new Rect(
                    -margin.Left,
                    -margin.Top,
                    NonNegative(desired.Width),
                    NonNegative(desired.Height));
            }

            _pending.Clear();
            _pendingSlots.Clear();
        }

        /// <summary>能解就记下矩形，解不了就挂到待办里等下一轮。</summary>
        private void Queue(UIElement child, int slot, Size area)
        {
            Rect box;
            if (TrySolve(child, slot, area, out box))
            {
                _boxes[child] = box;
                return;
            }

            _pending.Add(child);
            _pendingSlots.Add(slot);
        }

        /// <summary>
        /// 解一个子项的两条轴。结果存的是排版框（含外边距），<see cref="_boxes"/> 存的是视觉框，
        /// 好让别的子项按「看得见的那条边」来对齐。
        /// </summary>
        private bool TrySolve(UIElement child, int slot, Size area, out Rect visual)
        {
            visual = new Rect(0, 0, 0, 0);
            EdgeSet edges;
            ReadEdges(child, out edges);
            if (Waits(edges, true, child) || Waits(edges, false, child))
            {
                return false;
            }

            Thickness margin = ChildMargin(child);
            Size desired = child.DesiredSize;
            double preferredWidth = Math.Max(0, NonNegative(desired.Width) - margin.Left - margin.Right);
            double preferredHeight = Math.Max(0, NonNegative(desired.Height) - margin.Top - margin.Bottom);

            double x;
            double width;
            SolveAxis(edges, true, area.Width, margin, preferredWidth, out x, out width);

            double y;
            double height;
            SolveAxis(edges, false, area.Height, margin, preferredHeight, out y, out height);

            visual = new Rect(x, y, width, height);
            _rects[slot] = new Rect(
                x - margin.Left,
                y - margin.Top,
                width + margin.Left + margin.Right,
                height + margin.Top + margin.Bottom);
            return true;
        }

        /// <summary>
        /// 解一条轴，判定顺序与蓝本 <c>Solve</c> 一致：中线锚点保持自身尺寸；两端都实 → 拉开填满；
        /// 只有一端 → 贴住那端并保持自身尺寸；两端都不约束 → 落在面板近端加自己的外边距。
        /// </summary>
        private void SolveAxis(
            EdgeSet edges,
            bool horizontal,
            double panelEnd,
            Thickness margin,
            double preferred,
            out double start,
            out double size)
        {
            FluentRelativeAnchor startAnchor = horizontal ? edges.Left : edges.Top;
            FluentRelativeAnchor endAnchor = horizontal ? edges.Right : edges.Bottom;
            double before = EdgeValue(edges, horizontal, true, startAnchor, panelEnd, margin, preferred);
            double after = EdgeValue(edges, horizontal, false, endAnchor, panelEnd, margin, preferred);
            bool hasBefore = !double.IsNaN(before);
            bool hasAfter = !double.IsNaN(after);

            if (startAnchor == FluentRelativeAnchor.Center && hasBefore)
            {
                start = before;
                size = preferred;
            }
            else if (endAnchor == FluentRelativeAnchor.Center && hasAfter)
            {
                start = after - preferred;
                size = preferred;
            }
            else if (hasBefore && hasAfter)
            {
                start = before;
                size = Math.Max(0, after - before);
            }
            else if (hasBefore)
            {
                start = before;
                size = preferred;
            }
            else if (hasAfter)
            {
                start = after - preferred;
                size = preferred;
            }
            else
            {
                start = horizontal ? margin.Left : margin.Top;
                size = preferred;
            }

            start = Math.Max(0, start);
            size = Math.Max(0, size);
        }

        /// <summary>
        /// 某条边想落在哪个坐标（视觉框坐标），不约束时返回 <see cref="Unset"/>。
        /// 面板无约束（<paramref name="panelEnd"/> 无穷大）时，钉到远端与取中线都退化为不约束。
        /// </summary>
        private double EdgeValue(
            EdgeSet edges,
            bool horizontal,
            bool startEdge,
            FluentRelativeAnchor anchor,
            double panelEnd,
            Thickness margin,
            double preferred)
        {
            double reach = startEdge
                ? (horizontal ? margin.Left : margin.Top)
                : -(horizontal ? margin.Right : margin.Bottom);

            switch (anchor)
            {
                case FluentRelativeAnchor.PanelStart:
                    return reach;
                case FluentRelativeAnchor.PanelEnd:
                    return IsBounded(panelEnd) ? panelEnd + reach : Unset;
                case FluentRelativeAnchor.TargetStart:
                case FluentRelativeAnchor.TargetEnd:
                {
                    Rect box;
                    if (!TryBox(edges, horizontal, startEdge, anchor, out box))
                    {
                        return Unset;
                    }

                    double coordinate;
                    if (horizontal)
                    {
                        coordinate = anchor == FluentRelativeAnchor.TargetStart ? box.Left : box.Right;
                    }
                    else
                    {
                        coordinate = anchor == FluentRelativeAnchor.TargetStart ? box.Top : box.Bottom;
                    }

                    return coordinate + reach;
                }
                case FluentRelativeAnchor.Center:
                {
                    double middle;
                    Rect box;
                    if (TryBox(edges, horizontal, startEdge, anchor, out box))
                    {
                        middle = horizontal ? box.Left + box.Width / 2 : box.Top + box.Height / 2;
                    }
                    else if (IsBounded(panelEnd))
                    {
                        middle = panelEnd / 2;
                    }
                    else
                    {
                        return Unset;
                    }

                    return (startEdge ? middle - preferred / 2 : middle + preferred / 2) + reach;
                }
                default:
                    return Unset;
            }
        }

        /// <summary>取某条边参照的兄弟项已经摆好的视觉矩形。</summary>
        private bool TryBox(EdgeSet edges, bool horizontal, bool startEdge, FluentRelativeAnchor anchor, out Rect box)
        {
            box = new Rect(0, 0, 0, 0);
            UIElement reference = ResolveEdgeTarget(edges, horizontal, startEdge, anchor);
            if (reference == null)
            {
                return false;
            }

            return _boxes.TryGetValue(reference, out box);
        }

        /// <summary>该轴是否还在等一个尚未摆放的兄弟项。</summary>
        private bool Waits(EdgeSet edges, bool horizontal, UIElement self)
        {
            return WaitsEdge(edges, horizontal, true, horizontal ? edges.Left : edges.Top, self)
                || WaitsEdge(edges, horizontal, false, horizontal ? edges.Right : edges.Bottom, self);
        }

        /// <summary>单条边的参照兄弟项是否还没摆出来（没参照、参照自己、参照已摆好都不算等待）。</summary>
        private bool WaitsEdge(EdgeSet edges, bool horizontal, bool startEdge, FluentRelativeAnchor anchor, UIElement self)
        {
            UIElement reference = ResolveEdgeTarget(edges, horizontal, startEdge, anchor);
            if (reference == null || ReferenceEquals(reference, self))
            {
                return false;
            }

            return !_boxes.ContainsKey(reference);
        }

        /// <summary>边级参照优先，其次整份约束的公共参照（蓝本的 <c>ResolveTarget</c>）。</summary>
        private static UIElement ResolveEdgeTarget(EdgeSet edges, bool horizontal, bool startEdge, FluentRelativeAnchor anchor)
        {
            if (anchor != FluentRelativeAnchor.TargetStart && anchor != FluentRelativeAnchor.TargetEnd
                && anchor != FluentRelativeAnchor.Center)
            {
                return null;
            }

            UIElement edge = horizontal
                ? (startEdge ? edges.LeftTarget : edges.RightTarget)
                : (startEdge ? edges.TopTarget : edges.BottomTarget);

            return edge ?? edges.Target;
        }

        /// <summary>
        /// 汇出一个子项本轮生效的四条边：<see cref="ChildPlacementProperty"/> 整份覆盖，
        /// 否则从面板默认值出发叠加快捷附加属性（叠加顺序见类说明）。
        /// </summary>
        private void ReadEdges(UIElement child, out EdgeSet edges)
        {
            edges = new EdgeSet();
            edges.Left = FluentRelativeAnchor.PanelStart;
            edges.Top = FluentRelativeAnchor.PanelStart;
            edges.Right = FluentRelativeAnchor.None;
            edges.Bottom = FluentRelativeAnchor.None;

            FluentRelativePlacement placement = GetChildPlacement(child);
            if (placement != null)
            {
                edges.Target = placement.Target;
                edges.Left = placement.Left;
                edges.Right = placement.Right;
                edges.Top = placement.Top;
                edges.Bottom = placement.Bottom;
                edges.LeftTarget = placement.LeftTarget;
                edges.RightTarget = placement.RightTarget;
                edges.TopTarget = placement.TopTarget;
                edges.BottomTarget = placement.BottomTarget;
                return;
            }

            UIElement rightOf = GetRightOf(child);
            if (rightOf != null)
            {
                edges.Left = FluentRelativeAnchor.TargetEnd;
                edges.LeftTarget = rightOf;
                edges.Right = FluentRelativeAnchor.None;
            }

            UIElement leftOf = GetLeftOf(child);
            if (leftOf != null)
            {
                edges.Right = FluentRelativeAnchor.TargetStart;
                edges.RightTarget = leftOf;
                edges.Left = FluentRelativeAnchor.None;
            }

            UIElement below = GetBelow(child);
            if (below != null)
            {
                edges.Top = FluentRelativeAnchor.TargetEnd;
                edges.TopTarget = below;
                edges.Bottom = FluentRelativeAnchor.None;
            }

            UIElement above = GetAbove(child);
            if (above != null)
            {
                edges.Bottom = FluentRelativeAnchor.TargetStart;
                edges.BottomTarget = above;
                edges.Top = FluentRelativeAnchor.None;
            }

            UIElement alignLeft = GetAlignLeftWith(child);
            if (alignLeft != null)
            {
                edges.Left = FluentRelativeAnchor.TargetStart;
                edges.LeftTarget = alignLeft;
            }

            UIElement alignRight = GetAlignRightWith(child);
            if (alignRight != null)
            {
                edges.Right = FluentRelativeAnchor.TargetEnd;
                edges.RightTarget = alignRight;
            }

            UIElement alignTop = GetAlignTopWith(child);
            if (alignTop != null)
            {
                edges.Top = FluentRelativeAnchor.TargetStart;
                edges.TopTarget = alignTop;
            }

            UIElement alignBottom = GetAlignBottomWith(child);
            if (alignBottom != null)
            {
                edges.Bottom = FluentRelativeAnchor.TargetEnd;
                edges.BottomTarget = alignBottom;
            }

            if (GetCenterHorizontal(child))
            {
                edges.Left = FluentRelativeAnchor.Center;
                edges.Right = FluentRelativeAnchor.None;
            }

            if (GetCenterVertical(child))
            {
                edges.Top = FluentRelativeAnchor.Center;
                edges.Bottom = FluentRelativeAnchor.None;
            }
        }

        private static void OnChildPlacementChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentRelativePanel owner = FindOwner<FluentRelativePanel>(d);
            FluentRelativePlacement previous = e.OldValue as FluentRelativePlacement;
            if (previous != null && ReferenceEquals(previous.Owner, owner))
            {
                previous.Owner = null;
            }

            FluentRelativePlacement next = e.NewValue as FluentRelativePlacement;
            if (next != null)
            {
                next.Owner = owner;
            }

            if (owner != null)
            {
                owner.InvalidateMeasure();
            }
        }

        private static void OnRelationshipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            FluentRelativePanel owner = FindOwner<FluentRelativePanel>(d);
            if (owner != null)
            {
                owner.InvalidateMeasure();
            }
        }

        /// <summary>一个子项本轮生效的四条边及其参照，值类型以免每轮排版都分配对象。</summary>
        private struct EdgeSet
        {
            /// <summary>公共参照（边级参照为空时兜底）。</summary>
            public UIElement Target;

            /// <summary>左边归属。</summary>
            public FluentRelativeAnchor Left;

            /// <summary>右边归属。</summary>
            public FluentRelativeAnchor Right;

            /// <summary>上边归属。</summary>
            public FluentRelativeAnchor Top;

            /// <summary>下边归属。</summary>
            public FluentRelativeAnchor Bottom;

            /// <summary>左边专属参照。</summary>
            public UIElement LeftTarget;

            /// <summary>右边专属参照。</summary>
            public UIElement RightTarget;

            /// <summary>上边专属参照。</summary>
            public UIElement TopTarget;

            /// <summary>下边专属参照。</summary>
            public UIElement BottomTarget;
        }
    }
}
