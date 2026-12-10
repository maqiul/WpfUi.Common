using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace WpfUi.Common.Controls
{
    /// <summary>页面在导航缓存中的待遇。</summary>
    public enum NavigationCacheMode
    {
        /// <summary>不缓存：离开即丢弃，下次进入重新创建。</summary>
        Disabled,

        /// <summary>参与缓存：受 <see cref="FluentFrame.CacheSize"/> 约束，超出后按先进先出淘汰。</summary>
        Enabled,

        /// <summary>必须缓存：无论缓存容量多大都保留实例。</summary>
        Required
    }

    /// <summary>本次导航的来路。</summary>
    public enum NavigationMode
    {
        /// <summary>全新进入。</summary>
        New,

        /// <summary>后退。</summary>
        Back,

        /// <summary>前进。</summary>
        Forward,

        /// <summary>导航到当前页，仅刷新生命周期回调。</summary>
        Refresh
    }

    /// <summary><see cref="FluentFrame.Navigated"/> 与页面生命周期回调的负载。</summary>
    public sealed class NavigationEventArgs : EventArgs
    {
        internal NavigationEventArgs(Type pageType, object parameter, NavigationMode mode, NavigationCacheMode cacheMode)
        {
            PageType = pageType;
            Parameter = parameter;
            Mode = mode;
            CacheMode = cacheMode;
        }

        /// <summary>目标页面类型。</summary>
        public Type PageType { get; private set; }

        /// <summary>导航参数；同一类型带不同参数视为不同页面。</summary>
        public object Parameter { get; private set; }

        /// <summary>来路：新建、后退、前进或原地刷新。</summary>
        public NavigationMode Mode { get; private set; }

        /// <summary>目标页此刻生效的缓存模式。</summary>
        public NavigationCacheMode CacheMode { get; private set; }
    }

    /// <summary>需要感知导航进出的页面实现此接口。</summary>
    public interface INavigationAware
    {
        /// <summary>页面成为当前页之后调用。</summary>
        void OnNavigatedTo(NavigationEventArgs e);

        /// <summary>页面即将不再是当前页之前调用。</summary>
        void OnNavigatedFrom(NavigationEventArgs e);
    }

    /// <summary>
    /// 可导航页面的基类（对应 WinformUi 的 <c>FluentPage</c>）：自带 Fluent 表面底色与页面留白，
    /// 并声明自己的缓存模式。业务页面直接继承它，在 XAML 里把根元素换成
    /// <c>&lt;ui:FluentPage&gt;</c> 即可被 <see cref="FluentFrame"/> 导航。
    /// </summary>
    [ToolboxItem(false)]
    [Description("Fluent 页面基类；由 FluentFrame 负责导航与缓存。")]
    public class FluentPage : UserControl, INavigationAware
    {
        /// <summary>缓存模式。默认参与缓存。</summary>
        [Category("Fluent UI")]
        [DefaultValue(NavigationCacheMode.Enabled)]
        [Description("该页在导航帧中的缓存方式。")]
        public static readonly DependencyProperty NavigationCacheModeProperty = DependencyProperty.Register(
            "NavigationCacheMode",
            typeof(NavigationCacheMode),
            typeof(FluentPage),
            new PropertyMetadata(NavigationCacheMode.Enabled));

        public NavigationCacheMode NavigationCacheMode
        {
            get { return (NavigationCacheMode)GetValue(NavigationCacheModeProperty); }
            set { SetValue(NavigationCacheModeProperty, value); }
        }

        /// <summary>创建一个 Fluent 页面；<see cref="FluentFrame"/> 只会反射构造有无参构造函数的页面。</summary>
        public FluentPage()
        {
            Padding = new Thickness(24, 16, 24, 24);
            SetResourceReference(BackgroundProperty, "LayerFillDefaultBrush");
        }

        void INavigationAware.OnNavigatedTo(NavigationEventArgs e)
        {
            OnNavigatedTo(e);
        }

        void INavigationAware.OnNavigatedFrom(NavigationEventArgs e)
        {
            OnNavigatedFrom(e);
        }

        /// <summary>页面成为当前页之后调用。</summary>
        protected virtual void OnNavigatedTo(NavigationEventArgs e)
        {
        }

        /// <summary>页面即将不再是当前页之前调用。</summary>
        protected virtual void OnNavigatedFrom(NavigationEventArgs e)
        {
        }
    }

    /// <summary>
    /// 导航帧（对应 WinformUi 的 <c>FluentFrame</c>）：按类型 + 参数导航，自带前进/后退历史与页面缓存。
    /// <para>
    /// 刻意不复用 WPF 的 <see cref="Frame"/>：后者把历史挂到应用级 journal（后退键、地址栏语义），
    /// 且无法为同一类型按参数区分实例。这里页面实例直接留在可视树里、靠可见性切换，
    /// 缓存命中的页面因此保有绑定与输入焦点状态。
    /// </para>
    /// </summary>
    [ToolboxItem(true)]
    [Description("Fluent 导航帧；提供页面历史、前进后退与缓存。")]
    public class FluentFrame : Grid
    {
        /// <summary>同类型 + 同参数视为同一个页面实例。</summary>
        private sealed class NavigationKey : IEquatable<NavigationKey>
        {
            public NavigationKey(Type pageType, object parameter)
            {
                PageType = pageType;
                Parameter = parameter;
            }

            public Type PageType { get; private set; }

            public object Parameter { get; private set; }

            public bool Equals(NavigationKey other)
            {
                if (other == null)
                {
                    return false;
                }

                return PageType == other.PageType && Equals(Parameter, other.Parameter);
            }

            public override bool Equals(object obj)
            {
                return Equals(obj as NavigationKey);
            }

            public override int GetHashCode()
            {
                return (PageType.GetHashCode() * 397) ^ (Parameter == null ? 0 : Parameter.GetHashCode());
            }
        }

        private sealed class HistoryEntry
        {
            public NavigationKey Key;
        }

        private sealed class CacheEntry
        {
            public NavigationKey Key;
            public FrameworkElement Page;
        }

        private readonly List<HistoryEntry> _history = new List<HistoryEntry>();
        private readonly List<CacheEntry> _cacheOrder = new List<CacheEntry>();
        private readonly Dictionary<NavigationKey, CacheEntry> _cache = new Dictionary<NavigationKey, CacheEntry>();
        private NavigationKey _currentKey;
        private int _historyIndex = -1;
        private int _cacheSize = 10;

        /// <summary>导航完成（含原地刷新）后触发。</summary>
        public event EventHandler Navigated;

        /// <summary>当前显示的页面。</summary>
        public FrameworkElement CurrentPage { get; private set; }

        /// <summary>当前页面类型。</summary>
        public Type CurrentPageType
        {
            get { return _currentKey == null ? null : _currentKey.PageType; }
        }

        /// <summary>当前页面的导航参数。</summary>
        public object CurrentParameter
        {
            get { return _currentKey == null ? null : _currentKey.Parameter; }
        }

        /// <summary>当前页面生效的缓存模式。</summary>
        public NavigationCacheMode CurrentCacheMode { get; private set; }

        /// <summary>是否可以后退。</summary>
        public bool CanGoBack
        {
            get { return _historyIndex > 0; }
        }

        /// <summary>是否可以前进。</summary>
        public bool CanGoForward
        {
            get { return _historyIndex >= 0 && _historyIndex < _history.Count - 1; }
        }

        /// <summary>可缓存的 <see cref="NavigationCacheMode.Enabled"/> 页面数量；0 表示只保留当前页。</summary>
        [Category("Fluent UI")]
        [Description("Enabled 缓存模式的页面数量上限。")]
        public int CacheSize
        {
            get { return _cacheSize; }
            set
            {
                _cacheSize = value < 0 ? 0 : value;
                TrimCache(CurrentPage, null);
            }
        }

        /// <summary>
        /// 自定义页面工厂：需要向页面构造函数传参、或复用已有实例时替换默认的无参反射构造。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<Type, object, FrameworkElement> PageFactory { get; set; }

        /// <summary>导航到指定页面类型。</summary>
        public FrameworkElement Navigate(Type pageType)
        {
            return Navigate(pageType, null);
        }

        /// <summary>导航到指定页面类型并带上参数。</summary>
        public FrameworkElement Navigate(Type pageType, object parameter)
        {
            return NavigateCore(pageType, parameter, NavigationMode.New, true);
        }

        /// <summary>导航到 <typeparamref name="TPage"/>。</summary>
        public TPage Navigate<TPage>() where TPage : FrameworkElement
        {
            return (TPage)Navigate(typeof(TPage));
        }

        /// <summary>导航到 <typeparamref name="TPage"/> 并带上参数。</summary>
        public TPage Navigate<TPage>(object parameter) where TPage : FrameworkElement
        {
            return (TPage)Navigate(typeof(TPage), parameter);
        }

        /// <summary>后退一步；无可后退记录时不做任何事。</summary>
        public void GoBack()
        {
            if (!CanGoBack)
            {
                return;
            }

            _historyIndex--;
            NavigateCore(_history[_historyIndex].Key.PageType, _history[_historyIndex].Key.Parameter, NavigationMode.Back, false);
        }

        /// <summary>前进一步；无可前进记录时不做任何事。</summary>
        public void GoForward()
        {
            if (!CanGoForward)
            {
                return;
            }

            _historyIndex++;
            NavigateCore(_history[_historyIndex].Key.PageType, _history[_historyIndex].Key.Parameter, NavigationMode.Forward, false);
        }

        /// <summary>清空历史、缓存与当前页。</summary>
        public void ClearNavigation()
        {
            foreach (CacheEntry entry in _cacheOrder)
            {
                DropPage(entry.Page);
            }

            DropPage(CurrentPage);
            _cache.Clear();
            _cacheOrder.Clear();
            _history.Clear();
            _historyIndex = -1;
            _currentKey = null;
            CurrentPage = null;
        }

        private FrameworkElement NavigateCore(Type pageType, object parameter, NavigationMode mode, bool addToHistory)
        {
            if (pageType == null || !typeof(FrameworkElement).IsAssignableFrom(pageType))
            {
                throw new ArgumentException("pageType 必须是 FrameworkElement 的派生类型。", "pageType");
            }

            NavigationKey key = new NavigationKey(pageType, parameter);
            if (_currentKey != null && _currentKey.Equals(key) && CurrentPage != null)
            {
                NotifyPage(CurrentPage, true, new NavigationEventArgs(pageType, parameter, NavigationMode.Refresh, CurrentCacheMode));
                RaiseNavigated(pageType, parameter, NavigationMode.Refresh, CurrentCacheMode);
                return CurrentPage;
            }

            FrameworkElement target = GetOrCreatePage(key);

            if (CurrentPage != null)
            {
                NotifyPage(CurrentPage, false, new NavigationEventArgs(CurrentPageType, CurrentParameter, mode, CurrentCacheMode));
                if (CurrentCacheMode == NavigationCacheMode.Disabled
                    || (CurrentCacheMode == NavigationCacheMode.Enabled && _cacheSize == 0))
                {
                    DropPage(CurrentPage);
                }
                else
                {
                    CurrentPage.Visibility = Visibility.Collapsed;
                }
            }

            if (addToHistory)
            {
                if (_historyIndex >= 0 && _historyIndex < _history.Count - 1)
                {
                    _history.RemoveRange(_historyIndex + 1, _history.Count - _historyIndex - 1);
                }

                _history.Add(new HistoryEntry { Key = key });
                _historyIndex = _history.Count - 1;
            }

            _currentKey = key;
            CurrentPage = target;
            CurrentCacheMode = GetCacheMode(target);
            target.Visibility = Visibility.Visible;

            NotifyPage(target, true, new NavigationEventArgs(pageType, parameter, mode, CurrentCacheMode));
            RaiseNavigated(pageType, parameter, mode, CurrentCacheMode);
            return target;
        }

        private void RaiseNavigated(Type pageType, object parameter, NavigationMode mode, NavigationCacheMode cacheMode)
        {
            EventHandler handler = Navigated;
            if (handler != null)
            {
                handler(this, new NavigationEventArgs(pageType, parameter, mode, cacheMode));
            }
        }

        private FrameworkElement GetOrCreatePage(NavigationKey key)
        {
            CacheEntry cached;
            if (_cache.TryGetValue(key, out cached))
            {
                _cacheOrder.Remove(cached);
                _cacheOrder.Add(cached);
                return cached.Page;
            }

            FrameworkElement page = PageFactory == null
                ? Activator.CreateInstance(key.PageType) as FrameworkElement
                : PageFactory(key.PageType, key.Parameter);
            if (page == null)
            {
                throw new InvalidOperationException("页面工厂没有创建出可用的 FrameworkElement。");
            }

            Children.Add(page);
            page.Visibility = Visibility.Collapsed;

            NavigationCacheMode mode = GetCacheMode(page);
            if (mode != NavigationCacheMode.Disabled && (mode == NavigationCacheMode.Required || _cacheSize > 0))
            {
                var entry = new CacheEntry { Key = key, Page = page };
                _cache[key] = entry;
                _cacheOrder.Add(entry);
                TrimCache(CurrentPage, page);
            }

            return page;
        }

        private static NavigationCacheMode GetCacheMode(FrameworkElement page)
        {
            FluentPage fluentPage = page as FluentPage;
            return fluentPage == null ? NavigationCacheMode.Enabled : fluentPage.NavigationCacheMode;
        }

        private static void NotifyPage(FrameworkElement page, bool entering, NavigationEventArgs e)
        {
            INavigationAware aware = page as INavigationAware;
            if (aware == null)
            {
                return;
            }

            if (entering)
            {
                aware.OnNavigatedTo(e);
            }
            else
            {
                aware.OnNavigatedFrom(e);
            }
        }

        /// <summary>
        /// 超容量时按最早加入的顺序淘汰 Enabled 页面；Required 页面与正在使用的页面永不淘汰。
        /// </summary>
        private void TrimCache(FrameworkElement keepCurrent, FrameworkElement keepTarget)
        {
            int enabledCount = 0;
            foreach (CacheEntry entry in _cacheOrder)
            {
                if (GetCacheMode(entry.Page) == NavigationCacheMode.Enabled)
                {
                    enabledCount++;
                }
            }

            for (int i = 0; i < _cacheOrder.Count && enabledCount > _cacheSize; i++)
            {
                CacheEntry entry = _cacheOrder[i];
                if (entry.Page == keepCurrent || entry.Page == keepTarget
                    || GetCacheMode(entry.Page) != NavigationCacheMode.Enabled)
                {
                    continue;
                }

                _cacheOrder.RemoveAt(i);
                _cache.Remove(entry.Key);
                enabledCount--;
                i--;
                DropPage(entry.Page);
            }
        }

        private void DropPage(FrameworkElement page)
        {
            if (page == null)
            {
                return;
            }

            if (ReferenceEquals(CurrentPage, page))
            {
                CurrentPage = null;
            }

            if (Children.Contains(page))
            {
                Children.Remove(page);
            }
        }
    }
}
