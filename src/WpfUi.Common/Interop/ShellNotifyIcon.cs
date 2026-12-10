using System;
using System.Runtime.InteropServices;

namespace WpfUi.Common.Interop
{
    /// <summary>
    /// 系统托盘（通知区域）需要的 Win32 入口与结构体，手写 P/Invoke（与 <see cref="NativeMethods"/>
    /// 同一组织方式，不引入 CsWin32 一类的生成器依赖）。
    /// <para>
    /// 之所以要单独一套：本库是纯 WPF，蓝本（WinformUi 的 <c>FluentNotifyIcon</c>）直接用了
    /// <c>System.Windows.Forms.NotifyIcon</c>，而 WinForms 与 System.Drawing 都不该被一个 WPF 控件库拖进来
    /// （.NET 6+ 上 System.Drawing.Common 已经是 Windows-only 的独立包）。这里只做 shell 托盘的最小闭环：
    /// <c>shell32!Shell_NotifyIconW</c> 负责增 / 改 / 删，图标句柄由 GDI 的 <c>CreateIconIndirect</c>
    /// 或 <c>CreateIconFromResourceEx</c> 造出来，鼠标与气球消息由调用方自建的消息窗口接收。
    /// </para>
    /// <para>
    /// 结构体布局严格按 shellapi.h 的 <c>NOTIFYICONDATAW</c>：Unicode 字符集、默认打包，
    /// <c>szTip</c> 是 64 个 WCHAR（128 字节）、<c>szInfo</c> 是 256 个 WCHAR（512 字节）、
    /// <c>szInfoTitle</c> 是 64 个 WCHAR（128 字节）；<c>cbSize</c> 必须在运行时用
    /// <c>Marshal.SizeOf</c> 赋值——shell 靠它判定 32 / 64 位布局与结构版本，硬编码尺寸在 x64 上是错的。
    /// </para>
    /// </summary>
    internal static class ShellNotifyIcon
    {
        /// <summary>NIM_ADD：把图标加进通知区域。</summary>
        internal const int NIM_ADD = 0x00000000;

        /// <summary>NIM_MODIFY：按 uFlags 更新已注册图标的图标 / tooltip / 气球。</summary>
        internal const int NIM_MODIFY = 0x00000001;

        /// <summary>NIM_DELETE：从通知区域移除图标。</summary>
        internal const int NIM_DELETE = 0x00000002;

        /// <summary>NIM_SETFOCUS：把焦点还给托盘（菜单关闭后可用）。</summary>
        internal const int NIM_SETFOCUS = 0x00000003;

        /// <summary>NIM_SETVERSION：声明使用哪个版本的 NOTIFYICONDATA 语义。</summary>
        internal const int NIM_SETVERSION = 0x00000004;

        /// <summary>NIF_MESSAGE：本次调用带自定义回调消息号。</summary>
        internal const int NIF_MESSAGE = 0x00000001;

        /// <summary>NIF_ICON：本次调用要更新 hIcon。</summary>
        internal const int NIF_ICON = 0x00000002;

        /// <summary>NIF_TIP：本次调用要更新 szTip。</summary>
        internal const int NIF_TIP = 0x00000004;

        /// <summary>NIF_STATE：本次调用要更新 dwState / dwStateMask（本库不用）。</summary>
        internal const int NIF_STATE = 0x00000008;

        /// <summary>NIF_INFO：显示气球提示（szInfo / szInfoTitle / dwInfoFlags / 超时）。</summary>
        internal const int NIF_INFO = 0x00000010;

        /// <summary>NIF_GUID：用 guidItem 而不是 hWnd+uID 标识图标（本库不用）。</summary>
        internal const int NIF_GUID = 0x00000020;

        /// <summary>NIF_REALTIME：气球在鼠标位于图标上时延后显示。</summary>
        internal const int NIF_REALTIME = 0x00000040;

        /// <summary>NIF_SHOWTIP：菜单打开时仍显示 tooltip。</summary>
        internal const int NIF_SHOWTIP = 0x00000080;

        /// <summary>NIIF_NONE：气球不带图标。</summary>
        internal const int NIIF_NONE = 0x00000000;

        /// <summary>NIIF_INFO：气球带信息图标。</summary>
        internal const int NIIF_INFO = 0x00000001;

        /// <summary>NIIF_WARNING：气球带警告图标。</summary>
        internal const int NIIF_WARNING = 0x00000002;

        /// <summary>NIIF_ERROR：气球带错误图标。</summary>
        internal const int NIIF_ERROR = 0x00000003;

        /// <summary>NIIF_NOSOUND：气球不发声。</summary>
        internal const int NIIF_NOSOUND = 0x00000010;

        /// <summary>WM_APP 起点，托盘回调消息必须落在这个私有区间内。</summary>
        internal const int WM_APP = 0x00008000;

        /// <summary>本库托盘图标使用的回调消息号（shell 把鼠标消息放在它的 lParam 低 16 位）。</summary>
        internal const int WM_TRAY_CALLBACK = WM_APP + 0x3FF0;

        /// <summary>托盘回传的左键抬起（版本 4 起 shell 才会另外回传 *DBLCLK）。</summary>
        internal const int WM_LBUTTONUP = 0x0202;

        /// <summary>托盘回传的左键双击。</summary>
        internal const int WM_LBUTTONDBLCLK = 0x0203;

        /// <summary>托盘回传的右键抬起。</summary>
        internal const int WM_RBUTTONUP = 0x0205;

        /// <summary>托盘回传的右键双击。</summary>
        internal const int WM_RBUTTONDBLCLK = 0x0206;

        /// <summary>托盘回传的中键抬起。</summary>
        internal const int WM_MBUTTONUP = 0x0208;

        /// <summary>托盘回传的中键双击。</summary>
        internal const int WM_MBUTTONDBLCLK = 0x0209;

        /// <summary>NIN_SELECT：版本 4 下鼠标选中图标。</summary>
        internal const int NIN_SELECT = 0x0400;

        /// <summary>NIN_KEYSELECT：版本 4 下键盘选中图标。</summary>
        internal const int NIN_KEYSELECT = 0x0401;

        /// <summary>NIN_BALLOONSHOW：气球出现，对应蓝本的 BalloonTipShown。</summary>
        internal const int NIN_BALLOONSHOW = 0x0402;

        /// <summary>NIN_BALLOONHIDE：气球被系统撤走（对应蓝本的 BalloonTipClosed）。</summary>
        internal const int NIN_BALLOONHIDE = 0x0403;

        /// <summary>NIN_BALLOONTIMEOUT：气球超时关闭（也按 BalloonTipClosed 上报）。</summary>
        internal const int NIN_BALLOONTIMEOUT = 0x0404;

        /// <summary>NIN_BALLOONUSERCLICK：用户点了气球。</summary>
        internal const int NIN_BALLOONUSERCLICK = 0x0405;

        /// <summary>NOTIFYICON_VERSION_4：双击消息与坐标语义与现代 shell 一致。</summary>
        internal const int NOTIFYICON_VERSION_4 = 4;

        /// <summary>CreateIconFromResourceEx 的版本参数，图标资源固定用 0x00000003。</summary>
        internal const int ICON_RESOURCE_VERSION = 0x00000003;

        /// <summary>系统大图标宽（GetSystemMetrics 编号）。</summary>
        internal const int SM_CXICON = 11;

        /// <summary>系统大图标高（GetSystemMetrics 编号）。</summary>
        internal const int SM_CYICON = 12;

        /// <summary>消息窗口（HWND_MESSAGE）的父窗口伪句柄：窗口不显示、不参与 Z 序，只收消息。</summary>
        internal static readonly IntPtr HWND_MESSAGE = new IntPtr(-3);

        /// <summary>「explorer 重启」广播消息名，注册后托盘图标需要重新 NIM_ADD。</summary>
        internal const string TASKBAR_CREATED_MESSAGE = "TaskbarCreated";

        /// <summary>
        /// shell 的托盘增删改入口。<paramref name="dwMessage"/> 取 <c>NIM_*</c>，
        /// 返回 false 表示失败（最常见是 explorer 重启后句柄失效，或 cbSize 与布局不匹配）。
        /// </summary>
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        internal static extern bool Shell_NotifyIcon(int dwMessage, ref NotifyIconData lpData);

        /// <summary>弹菜单前把窗口切到前台，否则浮层不会在点击别处时自动关闭（托盘菜单的经典坑）。</summary>
        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool SetForegroundWindow(IntPtr hWnd);

        /// <summary>系统双击间隔（毫秒）。shell 版本低于 4 时用来自己判定双击。</summary>
        [DllImport("user32.dll")]
        internal static extern uint GetDoubleClickTime();

        /// <summary>注册广播消息名（如 <c>TaskbarCreated</c>）；返回 0 表示失败。</summary>
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        internal static extern int RegisterWindowMessage(string lpString);

        /// <summary>释放 <c>CreateIconIndirect</c> / <c>CreateIconFromResourceEx</c> 得到的图标句柄。</summary>
        [DllImport("user32.dll", SetLastError = true)]
        internal static extern bool DestroyIcon(IntPtr hIcon);

        /// <summary>删除 GDI 对象（这里用于释放造图标时的两幅 DIB）。</summary>
        [DllImport("gdi32.dll", SetLastError = true)]
        internal static extern bool DeleteObject(IntPtr hObject);

        /// <summary>
        /// 创建设备无关位图并把像素缓冲区地址给出来。32bpp / 1bpp 的 BI_RGB 都不需要调色板，
        /// 但单色 DIB 会读 header 之后的 2 个 RGBQUAD，所以 <see cref="BitmapInfo"/> 预留了槽位。
        /// </summary>
        [DllImport("gdi32.dll", SetLastError = true)]
        internal static extern IntPtr CreateDIBSection(IntPtr hdc, ref BitmapInfo bmi, int usage, out IntPtr ppvBits, IntPtr hSection, int offset);

        /// <summary>DIB 用法：按设备坐标取像素（造图标时 biHeight 用正值，即自底向上）。</summary>
        internal const int DIB_RGB_COLORS = 0;

        /// <summary>
        /// 由颜色面 + 掩码面合成一个 HICON（导出在 user32 而非 gdi32，写错会 EntryPointNotFound）。
        /// 注意 <see cref="IconInfo"/> 里两幅位图都应是自底向上（正高度）的 DIB：实测自顶向下的颜色面
        /// 会让本函数返回 NULL，此时调用方回退到 <see cref="CreateIcon"/>。
        /// </summary>
        [DllImport("user32.dll", SetLastError = true)]
        internal static extern IntPtr CreateIconIndirect(ref IconInfo info);

        /// <summary>
        /// 直接由内存位图缓冲造 HICON（同样导出在 user32）：不需要 DIB 段、不受 <c>ICONINFO</c> 的
        /// 位图朝向限制，所以作为 <see cref="CreateIconIndirect"/> 的回退路径。
        /// 两个缓冲都是自底向上、行按 DWORD 对齐：<paramref name="andBits"/> 是 1bpp AND 掩码，
        /// <paramref name="xorBits"/> 是 32bpp BGRA 颜色面。
        /// </summary>
        [DllImport("user32.dll", SetLastError = true)]
        internal static extern IntPtr CreateIcon(IntPtr hInstance, int width, int height, byte planes, byte bitCount, byte[] andBits, byte[] xorBits);

        /// <summary>
        /// 直接由 .ico 里单帧图像数据造 HICON（同样导出在 user32）。<paramref name="pbIconBits"/> 指向
        /// ICONDIR 之后那一帧的 BITMAPINFOHEADER / PNG 数据（PNG 帧在部分系统上会失败，调用方需自备回退路径）。
        /// </summary>
        [DllImport("user32.dll", SetLastError = true)]
        internal static extern IntPtr CreateIconFromResourceEx(byte[] pbIconBits, int cbIconBits, int fIcon, int dwVersion, int cxDesired, int cyDesired, int uFlags);

        /// <summary>
        /// <c>NOTIFYICONDATAW</c>。字段顺序、字符集、union 与保留位都必须和原生布局逐字节一致，
        /// 任何错位都会让 shell 读到垃圾 cbSize / 句柄，表现为「图标不显示」而不是报错。
        /// </summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct NotifyIconData
        {
            /// <summary>结构体字节数，运行时用 <c>Marshal.SizeOf</c> 赋值（shell 据此判定版本）。</summary>
            internal int cbSize;

            /// <summary>接收回调消息的窗口句柄（本库用消息窗口）。</summary>
            internal IntPtr hWnd;

            /// <summary>同一窗口内的图标标识，本库固定用 1。</summary>
            internal int uID;

            /// <summary><c>NIF_*</c> 的按位组合，指明本次调用要更新哪些字段。</summary>
            internal int uFlags;

            /// <summary>鼠标 / 气球通知回传的自定义消息号。</summary>
            internal int uCallbackMessage;

            /// <summary>托盘显示的图标句柄，由本库自己创建并负责 <c>DestroyIcon</c>。</summary>
            internal IntPtr hIcon;

            /// <summary>tooltip 文本，64 个 WCHAR（128 字节）含结尾 0，故有效长度 63。</summary>
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            internal string szTip;

            /// <summary>隐藏图标等状态位（NIF_STATE 时使用，本库保持 0）。</summary>
            internal int dwState;

            /// <summary>dwState 的掩码（本库保持 0）。</summary>
            internal int dwStateMask;

            /// <summary>气球正文，256 个 WCHAR（512 字节）。</summary>
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            internal string szInfo;

            /// <summary>
            /// <c>uTimeout</c> 与 <c>uVersion</c> 的联合体（同为 4 字节）：
            /// NIM_MODIFY + NIF_INFO 时当超时毫秒用，NIM_SETVERSION 时当版本号用。
            /// 64 位上它紧跟 szInfo 之后、并不因为指针宽度而改变大小，所以只能靠字段名注释区分语义。
            /// </summary>
            internal int uTimeoutOrVersion;

            /// <summary>气球标题，64 个 WCHAR（128 字节）。</summary>
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            internal string szInfoTitle;

            /// <summary><c>NIIF_*</c> 组合。</summary>
            internal int dwInfoFlags;

            /// <summary>版本 5 的 GUID 标识；本库不用 NIF_GUID，但要占住这 16 字节保证布局一致。</summary>
            [MarshalAs(UnmanagedType.Struct)]
            internal Guid guidItem;

            /// <summary>气球专用大图标；不使用同样要占位。</summary>
            internal IntPtr hBalloonIcon;
        }

        /// <summary>
        /// <c>ICONINFO</c>：两个 BOOL + 两幅位图。x64 上句柄按 8 字节对齐，总长 24 字节。
        /// <para>
        /// 两个 BOOL 用 <see cref="int"/> 而不是 <see cref="bool"/>：原生 <c>BOOL</c> 是 4 字节整数，
        /// 而托管 <c>bool</c> 只占 1 字节，即便标注 <c>[MarshalAs(UnmanagedType.Bool)]</c>，
        /// 顺序结构体按引用传递时也可能把后面的句柄字段错位到非预期偏移上（实测 bool 版造图标直接返回 NULL）。
        /// 用 int 表达既逐字节正确又完全不依赖封送器。
        /// </para>
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct IconInfo
        {
            /// <summary>非 0 造图标、0 造光标（<c>ICONINFO.fIcon</c>）。</summary>
            internal int fIcon;

            /// <summary>非 0 表示单色掩码是「抠掉」语义（图标固定传 <c>1</c>）。</summary>
            internal int fClipMask;

            /// <summary>颜色面（32bpp DIB）。</summary>
            internal IntPtr hbmColor;

            /// <summary>掩码面（1bpp DIB）。</summary>
            internal IntPtr hbmMask;
        }

        /// <summary><c>BITMAPINFO</c>：header 之后带 2 个 RGBQUAD 槽位，供 1bpp DIB 使用。</summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct BitmapInfo
        {
            /// <summary>位图头。</summary>
            internal BitmapInfoHeader bmiHeader;

            /// <summary>调色板槽位 0（单色 DIB 的黑色）。</summary>
            internal uint bmiColor0;

            /// <summary>调色板槽位 1（单色 DIB 的白色）。</summary>
            internal uint bmiColor1;
        }

        /// <summary><c>BITMAPINFOHEADER</c>，40 字节。</summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct BitmapInfoHeader
        {
            /// <summary>本结构字节数（40），不是 BITMAPINFO 的总长。</summary>
            internal int biSize;

            /// <summary>位图宽（像素）。</summary>
            internal int biWidth;

            /// <summary>负值 = 自顶向下的行序，正好和 WPF <c>CopyPixels</c> 的输出顺序一致。</summary>
            internal int biHeight;

            /// <summary>颜色平面数，固定 1。</summary>
            internal short biPlanes;

            /// <summary>每像素位数：颜色面 32、掩码面 1。</summary>
            internal short biBitCount;

            /// <summary>压缩方式，BI_RGB = 0（不压缩）。</summary>
            internal int biCompression;

            /// <summary>像素数据字节数，BI_RGB 下可留 0 由系统推算。</summary>
            internal int biSizeImage;

            /// <summary>水平参考分辨率，图标不需要，留 0。</summary>
            internal int biXPelsPerMeter;

            /// <summary>垂直参考分辨率，图标不需要，留 0。</summary>
            internal int biYPelsPerMeter;

            /// <summary>调色板项数，0 表示按位数取默认（单色即 2 项）。</summary>
            internal int biClrUsed;

            /// <summary>影响显示所需的调色板项数，0 表示全部。</summary>
            internal int biClrImportant;
        }

        /// <summary>把 <c>NOTIFYICONDATAW</c> 的 cbSize 填成当前运行时的真实尺寸。</summary>
        /// <param name="data">待填充的结构体（按引用传递）。</param>
        internal static void PrepareSize(ref NotifyIconData data)
        {
            data.cbSize = Marshal.SizeOf(typeof(NotifyIconData));
        }
    }
}
