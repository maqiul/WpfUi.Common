using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace WpfUi.Common.Controls
{
    /// <summary>图像图标：用 <see cref="ImageSource"/> 渲染，等比居中。</summary>
    public class ImageIcon : IconElement
    {
        public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
            nameof(Source),
            typeof(ImageSource),
            typeof(ImageIcon),
            new PropertyMetadata(null, OnSourceChanged));

        private Image _image;

        /// <summary>位图 / 矢量图像源。</summary>
        [Bindable(true)]
        [Category("Appearance")]
        public ImageSource Source
        {
            get { return (ImageSource)GetValue(SourceProperty); }
            set { SetValue(SourceProperty, value); }
        }

        protected override UIElement CreateCore()
        {
            _image = new Image
            {
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Focusable = false,
                Style = null
            };

            if (Source != null)
            {
                _image.Source = Source;
            }

            return _image;
        }

        private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ImageIcon icon = (ImageIcon)d;
            if (icon._image != null)
            {
                icon._image.Source = (ImageSource)e.NewValue;
            }
        }
    }
}
