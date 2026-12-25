using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using WpfUi.Common.Theming;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 空状态占位：一个大字形（或一张图）+ 标题 + 说明 + 一行操作，用来在列表、表格、搜索结果
    /// 没有数据时替掉一片空白。继承 <see cref="ContentControl"/>，<c>Content</c> 就是操作区，
    /// 往里放按钮即可，不放就只剩图文。
    /// <para>
    /// 三段文字任一为空时对应行整块收起，所以只写 <c>Title</c> 也能用。取色与字号全部来自主题字典，
    /// 切浅 / 深色后由 <c>DynamicResource</c> 就地刷新。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [ContentProperty("Content")]
    [DefaultProperty("Title")]
    [Description("空状态占位：字形加标题、说明与操作区。")]
    public class FluentEmptyState : ContentControl
    {
        static FluentEmptyState()
        {
            FluentContainerDefaults.Apply(typeof(FluentEmptyState));
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FluentEmptyState), new FrameworkPropertyMetadata(typeof(FluentEmptyState)));
        }

        /// <summary>创建空状态占位，字形为 <see cref="SymbolRegular.Box24"/>。</summary>
        public FluentEmptyState()
        {
            ApplicationThemeManager.EnsureInstalled(this);
        }

        /// <summary>标题文字，例如「还没有工单」。为空时标题行收起。</summary>
        [Category("Fluent UI")]
        [Description("标题文字，为空时标题行收起。")]
        public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
            "Title",
            typeof(string),
            typeof(FluentEmptyState),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public string Title
        {
            get { return (string)GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }

        /// <summary>说明文字，例如「新建一条工单后会显示在这里」。为空时说明行收起。</summary>
        [Category("Fluent UI")]
        [Description("说明文字，为空时说明行收起。")]
        public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
            "Description",
            typeof(string),
            typeof(FluentEmptyState),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public string Description
        {
            get { return (string)GetValue(DescriptionProperty); }
            set { SetValue(DescriptionProperty, value); }
        }

        /// <summary>图形字形，默认一个空箱子。</summary>
        [Category("Fluent UI")]
        [Description("空状态的字形图标。")]
        public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
            "Glyph",
            typeof(SymbolRegular),
            typeof(FluentEmptyState),
            new FrameworkPropertyMetadata(SymbolRegular.Box24, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public SymbolRegular Glyph
        {
            get { return (SymbolRegular)GetValue(GlyphProperty); }
            set { SetValue(GlyphProperty, value); }
        }

        /// <summary>字形与图片的边长（二者共用同一块画布）。</summary>
        [Category("Fluent UI")]
        [Description("字形与图片的边长。")]
        public static readonly DependencyProperty GlyphSizeProperty = DependencyProperty.Register(
            "GlyphSize",
            typeof(double),
            typeof(FluentEmptyState),
            new FrameworkPropertyMetadata(48d, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceGlyphSize));

        public double GlyphSize
        {
            get { return (double)GetValue(GlyphSizeProperty); }
            set { SetValue(GlyphSizeProperty, value); }
        }

        /// <summary>字形画布的最大边长，超出的一律夹到该值（写 NaN 或负数也夹回来）。</summary>
        public const double MaxGlyphSize = 512;

        private const double DefaultGlyphSize = 48d;

        private static object CoerceGlyphSize(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (double.IsNaN(value))
            {
                return DefaultGlyphSize;
            }

            if (value < 1d)
            {
                return 1d;
            }

            return value > MaxGlyphSize ? MaxGlyphSize : value;
        }

        /// <summary>
        /// 用一张位图替掉字形；为空时显示 <see cref="Glyph"/>。
        /// 两者都给时以图片为准，字形不叠画。
        /// </summary>
        [Category("Fluent UI")]
        [Description("用位图替掉字形；为空时显示字形。")]
        public static readonly DependencyProperty ImageSourceProperty = DependencyProperty.Register(
            "ImageSource",
            typeof(ImageSource),
            typeof(FluentEmptyState),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure));

        public ImageSource ImageSource
        {
            get { return (ImageSource)GetValue(ImageSourceProperty); }
            set { SetValue(ImageSourceProperty, value); }
        }

        /// <summary>标题与说明可占的最大宽度，超出自动换行；无约束时靠它把占位块收成一条。</summary>
        [Category("Fluent UI")]
        [Description("标题与说明可占的最大宽度，超出自动换行。")]
        public static readonly DependencyProperty TextMaxWidthProperty = DependencyProperty.Register(
            "TextMaxWidth",
            typeof(double),
            typeof(FluentEmptyState),
            new FrameworkPropertyMetadata(320d, FrameworkPropertyMetadataOptions.AffectsMeasure, null, CoerceTextMaxWidth));

        public double TextMaxWidth
        {
            get { return (double)GetValue(TextMaxWidthProperty); }
            set { SetValue(TextMaxWidthProperty, value); }
        }

        /// <summary>文字块的最大宽度上限。</summary>
        public const double MaxTextWidth = 4096;

        private const double DefaultTextMaxWidth = 320d;

        private static object CoerceTextMaxWidth(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            if (double.IsNaN(value))
            {
                return DefaultTextMaxWidth;
            }

            return value > MaxTextWidth ? MaxTextWidth : (value < 1d ? 1d : value);
        }
    }
}
