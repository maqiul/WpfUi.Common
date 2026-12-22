using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using WpfUi.Common.Controls;

namespace WpfUi.Common.Demo46.Pages
{
    /// <summary>
    /// 列表与数据页：对齐蓝本 ListPage 的六个区块（ListBox/CheckedListBox、ListView 详情视图、
    /// TreeView、GridView 磁贴、DataGrid、TreeGrid），页面末尾保留 WPF 库特有的
    /// Transfer / Pagination / PropertyGrid 扩展区块。
    /// </summary>
    public partial class DataPage : FluentPage
    {
        /// <summary>演示模型：城市（人口按蓝本用「百万」为单位的浮点数）。</summary>
        private sealed class CityInfo
        {
            public string Name { get; set; }
            public string Code { get; set; }
            public double Population { get; set; }
        }

        /// <summary>演示模型：属性网格宿主对象。</summary>
        private sealed class DemoDocument
        {
            [Category("基本信息")]
            [DisplayName("标题")]
            [Description("文档标题，随便改改试试。")]
            public string Title { get; set; }

            [Category("基本信息")]
            [DisplayName("作者")]
            public string Author { get; set; }

            [Category("统计")]
            [DisplayName("字数")]
            public int WordCount { get; set; }

            [Category("统计")]
            [DisplayName("完成度")]
            public double Progress { get; set; }

            [Category("选项")]
            [DisplayName("启用修订")]
            public bool TrackChanges { get; set; }

            [Category("选项")]
            [DisplayName("创建时间")]
            public DateTime Created { get; set; }

            public DemoDocument()
            {
                Title = "示例文档";
                Author = "WpfUi.Common";
                WordCount = 12345;
                Progress = 0.68;
                TrackChanges = true;
                Created = new DateTime(2026, 1, 20, 9, 30, 0);
            }
        }

        /// <summary>页面数据上下文：XAML 里按属性名取不同数据源。</summary>
        private sealed class DemoDataContext
        {
            public List<string> CityNames { get; set; }
            public List<CityInfo> CityRows { get; set; }
            public List<FluentTreeNode> RegionNodes { get; set; }
        }

        public DataPage()
        {
            InitializeComponent();

            DemoDataContext context = new DemoDataContext();
            context.CityNames = BuildCityNames();
            context.CityRows = BuildCityRows();
            context.RegionNodes = BuildRegionNodes();
            DataContext = context;

            // 蓝本的 SelectedIndex=0 与默认勾选放代码里做：XAML 同时写初始状态和事件会踩解析期空引用
            CityList.SelectedIndex = 0;
            Checks.SetItemChecked(0, true);

            Tiles.DataSource = BuildTileNames();
            Tiles.IconSelector = new Func<object, SymbolRegular>(SelectTileIcon);

            // 蓝本同款：DetailsView + Columns 走 XAML，逐列文字由 SubItemSelector 给（委托是代码，只能在这儿挂）
            DetailList.SubItemSelector = new Func<object, string[]>(delegate (object item)
            {
                CityInfo city = item as CityInfo;
                return city == null ? new string[0] : new string[] { city.Name, city.Code };
            });

            BuildTreeGrid();
            BuildTransfer();

            Props.SelectedObject = new DemoDocument();
        }

        /// <summary>单选列表数据源：蓝本 DemoAssets.Cities 的六座城市。</summary>
        private static List<string> BuildCityNames()
        {
            List<string> list = new List<string>();
            list.Add("北京");
            list.Add("上海");
            list.Add("广州");
            list.Add("深圳");
            list.Add("杭州");
            list.Add("成都");
            return list;
        }

        /// <summary>ListView 与 DataGrid 共用的城市行数据（蓝本六行，人口单位：百万）。</summary>
        private static List<CityInfo> BuildCityRows()
        {
            List<CityInfo> list = new List<CityInfo>();
            list.Add(new CityInfo { Name = "北京", Code = "BJ", Population = 21.8 });
            list.Add(new CityInfo { Name = "上海", Code = "SH", Population = 24.9 });
            list.Add(new CityInfo { Name = "广州", Code = "GZ", Population = 18.7 });
            list.Add(new CityInfo { Name = "深圳", Code = "SZ", Population = 17.6 });
            list.Add(new CityInfo { Name = "杭州", Code = "HZ", Population = 12.2 });
            list.Add(new CityInfo { Name = "成都", Code = "CD", Population = 21.2 });
            return list;
        }

        /// <summary>磁贴数据源：蓝本的「应用 1..12」。</summary>
        private static List<string> BuildTileNames()
        {
            List<string> list = new List<string>();
            for (int i = 1; i <= 12; i++)
            {
                list.Add("应用 " + i.ToString());
            }

            return list;
        }

        /// <summary>磁贴图标统一用 Apps 符号，对应蓝本的 IconSelector。</summary>
        private static SymbolRegular SelectTileIcon(object item)
        {
            return SymbolRegular.Apps24;
        }

        /// <summary>创建一个无图标树节点。</summary>
        private static FluentTreeNode MakeNode(string text)
        {
            FluentTreeNode node = new FluentTreeNode();
            node.Text = text;
            return node;
        }

        /// <summary>树数据源：蓝本的华东/华北/华南三区，首个根节点默认展开。</summary>
        private static List<FluentTreeNode> BuildRegionNodes()
        {
            List<FluentTreeNode> roots = new List<FluentTreeNode>();

            FluentTreeNode east = MakeNode("华东");
            east.Nodes.Add(MakeNode("上海"));
            east.Nodes.Add(MakeNode("杭州"));
            east.IsExpanded = true;
            roots.Add(east);

            FluentTreeNode north = MakeNode("华北");
            north.Nodes.Add(MakeNode("北京"));
            roots.Add(north);

            FluentTreeNode south = MakeNode("华南");
            south.Nodes.Add(MakeNode("广州"));
            south.Nodes.Add(MakeNode("深圳"));
            roots.Add(south);

            return roots;
        }

        /// <summary>TreeGrid 的列已在 XAML 声明，这里按蓝本填节点：src(展开) 下挂 Controls 与 Program.cs，另有 README.md 根节点。</summary>
        private void BuildTreeGrid()
        {
            FluentTreeGridNode src = new FluentTreeGridNode("src");
            src.Cells.Add("文件夹");
            src.Cells.Add("—");
            src.IsExpanded = true;

            FluentTreeGridNode controls = new FluentTreeGridNode("Controls");
            controls.Cells.Add("文件夹");
            controls.Cells.Add("—");

            FluentTreeGridNode program = new FluentTreeGridNode("Program.cs");
            program.Cells.Add("代码");
            program.Cells.Add("1 KB");

            src.Nodes.Add(controls);
            src.Nodes.Add(program);

            FluentTreeGridNode readme = new FluentTreeGridNode("README.md");
            readme.Cells.Add("文档");
            readme.Cells.Add("9 KB");

            TreeGrid.RootNodes.Add(src);
            TreeGrid.RootNodes.Add(readme);
            TreeGrid.Rebuild();
        }

        /// <summary>穿梭框数据源（扩展区块沿用原有内容）。</summary>
        private void BuildTransfer()
        {
            ObservableCollection<string> source = new ObservableCollection<string>();
            source.Add("北京");
            source.Add("上海");
            source.Add("广州");
            source.Add("深圳");
            source.Add("杭州");
            ObservableCollection<string> target = new ObservableCollection<string>();
            target.Add("成都");

            Shuttle.SourceItems = source;
            Shuttle.TargetItems = target;
        }

        // ------------------------------------------------------------ 事件回显

        /// <summary>单选列表换城市：回显「已选: X」。</summary>
        private void OnCityListChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CityList == null || CityEchoLabel == null)
            {
                return;
            }

            string city = CityList.SelectedItem as string;
            if (city == null)
            {
                CityEchoLabel.Text = "已选: —";
            }
            else
            {
                CityEchoLabel.Text = "已选: " + city;
            }
        }

        /// <summary>磁贴点击：回显「已选: X」，与蓝本的 ItemClicked 一致。</summary>
        private void OnTileClicked(object sender, FluentGridViewItemClickEventArgs e)
        {
            if (Tiles == null || TileEchoLabel == null)
            {
                return;
            }

            TileEchoLabel.Text = "已选: " + Convert.ToString(e.Item);
        }

        /// <summary>穿梭完成：回显右侧项数与本次移动的方向、数量。</summary>
        private void OnTransferChanged(object sender, FluentTransferEventArgs e)
        {
            if (Shuttle == null || TransferEchoLabel == null)
            {
                return;
            }

            TransferEchoLabel.Text = "右侧:" + Shuttle.TargetItems.Count.ToString() + " 项（方向 " + e.Direction.ToString() + "，" + e.Items.Count.ToString() + " 项）";
        }

        /// <summary>按钮把选中项移动到右侧。</summary>
        private void OnMoveSelectedClick(object sender, RoutedEventArgs e)
        {
            if (Shuttle == null || TransferEchoLabel == null)
            {
                return;
            }

            Shuttle.MoveSelected();
            TransferEchoLabel.Text = "右侧:" + Shuttle.TargetItems.Count.ToString() + " 项";
        }

        /// <summary>按钮把右侧全部移回左侧。</summary>
        private void OnMoveAllBackClick(object sender, RoutedEventArgs e)
        {
            if (Shuttle == null || TransferEchoLabel == null)
            {
                return;
            }

            Shuttle.MoveAllBack();
            TransferEchoLabel.Text = "右侧:" + Shuttle.TargetItems.Count.ToString() + " 项";
        }

        /// <summary>分页换页：回显当前页与总页数。</summary>
        private void OnPageIndexChanged(object sender, FluentPaginationEventArgs e)
        {
            if (Pager == null || PagerEchoLabel == null)
            {
                return;
            }

            PagerEchoLabel.Text = "当前页:" + e.PageIndex.ToString() + " / " + e.PageCount.ToString();
        }

        /// <summary>属性网格改值：弹 Toast 显示旧值到新值。</summary>
        private void OnPropertyGridChanged(object sender, FluentPropertyGridValueChangedEventArgs e)
        {
            if (Props == null)
            {
                return;
            }

            FluentToast.Show("属性网格", e.PropertyName + ": " + Convert.ToString(e.OldValue) + " → " + Convert.ToString(e.NewValue), InfoBarSeverity.Success);
        }

        /// <summary>灌 60 条轮转级别的日志，回显总数与可见数。</summary>
        private void OnLogFillClick(object sender, RoutedEventArgs e)
        {
            string[] sources = { "AuthService", "OrderApi", "DbPool", "UiShell", "SyncJob" };
            for (int i = 0; i < 60; i++)
            {
                LogView.Append((FluentLogLevel)(i % 6), "第 " + (i + 1).ToString() + " 条：处理完成，耗时 " + (i * 37 % 900).ToString() + " ms", sources[i % sources.Length]);
            }

            LogEchoLabel.Text = "日志:" + LogView.TotalCount.ToString() + " 条 / 可见 " + LogView.VisibleCount.ToString() + " 条";
        }

        /// <summary>追加一条带嵌套异常的致命错误。</summary>
        private void OnLogErrorClick(object sender, RoutedEventArgs e)
        {
            Exception inner = new InvalidOperationException("订单号不能为空");
            LogView.Fatal("提交订单失败", "OrderApi", new ApplicationException("上游返回 502，已重试 3 次", inner));
            LogEchoLabel.Text = "日志:" + LogView.TotalCount.ToString() + " 条（错误 " + LogView.CountFor(FluentLogLevel.Fatal).ToString() + " 条）";
        }

        /// <summary>用文本写入器把一段多行文本喂进日志，验证按行拆分。</summary>
        private void OnLogWriterClick(object sender, RoutedEventArgs e)
        {
            using (var writer = LogView.CreateTextWriter(FluentLogLevel.Warn, "Writer"))
            {
                writer.WriteLine("[ERROR] 写入器里的错误前缀会被识别");
                writer.Write("这条没有换行，");
                writer.WriteLine("和下一段拼成一条");
            }

            LogEchoLabel.Text = "日志:" + LogView.TotalCount.ToString() + " 条（写入器补了 2 条）";
        }

        /// <summary>导出当前可见条目到临时目录。</summary>
        private void OnLogExportClick(object sender, RoutedEventArgs e)
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wpfui-demo46-log.csv");
            int rows = LogView.ExportTo(path, FluentLogExportFormat.Csv);
            FluentToast.Show("日志导出", "已写 " + rows.ToString() + " 行到 " + path, InfoBarSeverity.Success);
        }

        /// <summary>双击日志条目：Toast 显示消息。</summary>
        private void OnLogViewActivated(object sender, FluentLogEntryEventArgs e)
        {
            FluentToast.Show("日志条目", e.Entry.Level.ToString() + ": " + e.Entry.Message, InfoBarSeverity.Informational);
        }

        /// <summary>终端进度条：回车覆写同一行，结束后换行。</summary>
        private void OnTerminalProgressClick(object sender, RoutedEventArgs e)
        {
            var timer = new System.Windows.Threading.DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(120);
            int[] step = { 0 };
            timer.Tick += delegate
            {
                step[0]++;
                int filled = Math.Min(20, step[0]);
                Terminal.AppendText("\r下载中 [" + new string('#', filled) + new string('.', 20 - filled) + "] " + (filled * 5).ToString() + "%");
                if (step[0] >= 20)
                {
                    timer.Stop();
                    Terminal.WriteLine(string.Empty);
                    Terminal.WriteLine(FluentLogLevel.Info, "下载完成");
                    TerminalEchoLabel.Text = "终端:" + Terminal.LineCount.ToString() + " 行";
                }
            };
            timer.Start();
        }

        /// <summary>终端 ANSI 色板：16 色、256 色、真彩与粗体。</summary>
        private void OnTerminalAnsiClick(object sender, RoutedEventArgs e)
        {
            Terminal.WriteLine("\u001b[31m红\u001b[0m \u001b[32m绿\u001b[0m \u001b[33m黄\u001b[0m \u001b[36m青\u001b[0m \u001b[35m紫\u001b[0m \u001b[90m灰\u001b[0m");
            Terminal.WriteLine("\u001b[1m粗体\u001b[22m \u001b[2m暗色\u001b[22m");
            for (int i = 0; i < 256; i += 8)
            {
                Terminal.AppendText(string.Format("\u001b[38;5;{0}m{1:X2}", i, i));
            }

            Terminal.AppendText("\u001b[0m");
            Terminal.WriteLine(string.Empty);
            Terminal.WriteLine("\u001b[38;2;255;140;60m真橙\u001b[0m \u001b[38;2;70;170;255m真蓝\u001b[0m \u001b[39m默认\u001b[0m");
            TerminalEchoLabel.Text = "终端:" + Terminal.LineCount.ToString() + " 行";
        }

        /// <summary>清空终端输出。</summary>
        private void OnTerminalClearClick(object sender, RoutedEventArgs e)
        {
            Terminal.Clear();
            TerminalEchoLabel.Text = "终端:0 行";
        }

        /// <summary>双击终端某行：回显行号。</summary>
        private void OnTerminalActivated(object sender, FluentConsoleLineEventArgs e)
        {
            TerminalEchoLabel.Text = "终端:双击第 " + e.LineIndex.ToString() + " 行";
        }
    }
}
