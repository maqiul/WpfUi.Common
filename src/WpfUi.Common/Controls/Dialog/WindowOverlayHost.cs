using System;
using System.Windows;
using System.Windows.Controls;

namespace WpfUi.Common.Controls
{
    /// <summary>
    /// 窗口内遮罩层的挂载器：把窗口原本的内容包进一层 Grid，再把遮罩叠在上面。
    /// WPF 的自定义窗口模板里没有 AdornerDecorator，取不到 AdornerLayer，
    /// 因此改用「换 Content」的方式承载，关闭时原样还原。
    /// </summary>
    internal sealed class WindowOverlayHost
    {
        private readonly Window _owner;
        private readonly Grid _root;
        private readonly object _originalContent;
        private UIElement _originalChild;
        private bool _attached;

        public WindowOverlayHost(Window owner)
        {
            _owner = owner;
            _originalContent = owner.Content;
            _originalChild = _originalContent as UIElement;
            if (_originalChild == null && _originalContent != null)
            {
                // 内容可能是字符串之类的非可视化对象，垫一层 ContentControl 才能进 Grid
                _originalChild = new ContentControl
                {
                    Content = _originalContent,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    VerticalContentAlignment = VerticalAlignment.Stretch
                };
            }

            _root = new Grid();
        }

        /// <summary>把若干遮罩元素按顺序叠到窗口内容之上。</summary>
        public void Attach(params UIElement[] overlays)
        {
            // 先把原内容从窗口上摘下来：它还挂着 Window 的逻辑父级，直接塞进包装 Grid 会报「已是另一元素的逻辑子元素」
            _owner.Content = null;
            foreach (UIElement overlay in overlays)
            {
                if (overlay != null)
                {
                    _root.Children.Add(overlay);
                }
            }

            if (_originalChild != null && !_root.Children.Contains(_originalChild))
            {
                _root.Children.Insert(0, _originalChild);
            }

            _owner.Content = _root;
            _attached = true;
        }

        /// <summary>还原窗口原本的内容。</summary>
        public void Detach()
        {
            if (!_attached)
            {
                return;
            }

            _owner.Content = null;
            _root.Children.Clear();
            _owner.Content = _originalContent;
            _attached = false;
        }
    }
}
