using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Advanced_Combat_Tracker;

namespace RainbowMage.OverlayPlugin
{
    public class TabControlExt : TabControl
    {
        #region DPI 缩放

        float dpiScale = 0;
        float DpiScale
        {
            get
            {
                if (dpiScale == 0)
                {
                    try { dpiScale = ActGlobals.oFormActMain.DpiScale; }
                    catch { dpiScale = 1; }
                }
                return dpiScale;
            }
        }

        int Dpi(float value)
        {
            return (int)(value * DpiScale);
        }

        #endregion

        #region 现代化配色方案

        // 侧边栏
        static readonly Color SidebarBg = Color.FromArgb(243, 243, 243);            // 浅灰色背景，契合 Windows 浅色主题
        static readonly Color SidebarBorderColor = Color.FromArgb(226, 226, 226);   // 右侧分割线

        // 标签项状态
        static readonly Color ItemSelectedBg = Color.FromArgb(255, 255, 255);       // 选中态背景（纯白，与主内容区融为一体/凸显）
        static readonly Color ItemHoverBg = Color.FromArgb(234, 234, 234);          // 悬停态背景

        // 高亮色（选中项左侧高亮条）
        static readonly Color AccentColor = Color.FromArgb(0, 120, 215);            // Windows 经典强调色（蓝）

        // 文字
        static readonly Color TextNormal = Color.FromArgb(51, 51, 51);              // 普通文字
        static readonly Color TextSelected = Color.FromArgb(0, 0, 0);               // 选中文字
        static readonly Color TextSubtitle = Color.FromArgb(102, 102, 102);         // 副标题

        // 内容区
        static readonly Color ContentBg = SystemColors.ControlLightLight;

        #endregion

        #region 状态追踪

        bool itemSizeSet = false;
        int hoveredIndex = -1;

        // 悬停动画进度数组（0.0 → 1.0）
        float[] hoverProgress;
        Timer animTimer;

        #endregion

        public TabControlExt() : base()
        {
            Alignment = TabAlignment.Left;

            SetStyle(ControlStyles.AllPaintingInWmPaint, true);
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.UserPaint, true);

            DoubleBuffered = true;
            SizeMode = TabSizeMode.Fixed;
            BackColor = Color.Transparent;

            // 约 60fps 的动画定时器，用于悬停过渡效果
            animTimer = new Timer { Interval = 16 };
            animTimer.Tick += OnAnimationTick;
        }

        #region 鼠标交互 & 动画

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = HitTestTab(e.Location);
            if (idx != hoveredIndex)
            {
                hoveredIndex = idx;
                EnsureProgressArray();
                animTimer.Start();
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoveredIndex != -1)
            {
                hoveredIndex = -1;
                EnsureProgressArray();
                animTimer.Start();
                Invalidate();
            }
        }

        private void OnAnimationTick(object sender, EventArgs e)
        {
            if (hoverProgress == null) return;

            bool stillAnimating = false;
            for (int i = 0; i < hoverProgress.Length && i < TabCount; i++)
            {
                float target = (i == hoveredIndex) ? 1f : 0f;
                float diff = target - hoverProgress[i];
                if (Math.Abs(diff) > 0.01f)
                {
                    hoverProgress[i] += diff * 0.3f; // 缓动因子
                    stillAnimating = true;
                }
                else
                {
                    hoverProgress[i] = target;
                }
            }

            if (stillAnimating)
                Invalidate();
            else
                animTimer.Stop();
        }

        private void EnsureProgressArray()
        {
            if (hoverProgress == null || hoverProgress.Length < TabCount)
                hoverProgress = new float[Math.Max(TabCount, 1)];
        }

        /// <summary>
        /// 根据坐标命中测试，返回标签索引；未命中返回 -1。
        /// </summary>
        private int HitTestTab(Point pt)
        {
            for (int i = 0; i < TabCount; i++)
            {
                if (GetFixedTabRect(i).Contains(pt))
                    return i;
            }
            return -1;
        }

        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONDBLCLK = 0x0203;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_LBUTTONDOWN || m.Msg == WM_LBUTTONDBLCLK)
            {
                Point pt = this.PointToClient(Cursor.Position);
                int hitIndex = HitTestTab(pt);

                if (hitIndex != -1)
                {
                    if (SelectedIndex != hitIndex)
                        SelectedIndex = hitIndex;
                    
                    this.Focus();
                    // 拦截左键点击消息，避免原生机制因多列跳动而产生的错误坐标触发
                    return;
                }
            }
            base.WndProc(ref m);
        }

        #endregion

        #region 自定义绘制

        /// <summary>
        /// 获取固定的标签绘制区域，避免原生的多列左右横跳行为。
        /// </summary>
        private Rectangle GetFixedTabRect(int index)
        {
            if (index < 0 || index >= TabCount) return Rectangle.Empty;

            int colWidth = ItemSize.Height;
            int logicalCol = 0;
            int lastY = -1;
            
            for (int i = 0; i <= index; i++)
            {
                Rectangle r = GetTabRect(i);
                // Windows原生排版中，只要Y值回跳或相等，就说明换列了
                if (i > 0 && r.Y <= lastY)
                {
                    logicalCol++;
                }
                lastY = r.Y;
            }

            Rectangle nativeRect = GetTabRect(index);
            int newX = logicalCol * colWidth;

            return new Rectangle(newX, nativeRect.Y, colWidth, nativeRect.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // 延迟设置项目尺寸（构造函数中设置无效）
            // 宽度 = Dpi(160), 高度 = Dpi(40) （减小高度使列表更紧凑）
            if (!itemSizeSet)
            {
                itemSizeSet = true;
                ItemSize = new Size(Dpi(40), Dpi(160));
            }

            EnsureProgressArray();

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // 先用内容区背景色填充整个控件
            g.Clear(ContentBg);

            // 计算侧边栏区域
            int cols = Math.Max(RowCount, 1);
            int sidebarWidth = ItemSize.Height * cols;
            Rectangle sidebarRect = new Rectangle(0, 0, sidebarWidth, Height);

            // 绘制侧边栏背景
            using (var brush = new SolidBrush(SidebarBg))
                g.FillRectangle(brush, sidebarRect);

            // 绘制右侧及列间垂直分割线
            using (var pen = new Pen(SidebarBorderColor))
            {
                for (int c = 1; c <= cols; c++)
                {
                    int lineX = c * ItemSize.Height - 1;
                    g.DrawLine(pen, lineX, 0, lineX, Height);
                }
            }

            // 绘制各标签项
            int accentW = Dpi(3);
            int paddingX = Dpi(10); // 文字左边距

            // 项之间的底部分割线颜色，比背景稍深一点的浅灰色
            Color itemDividerColor = Color.FromArgb(230, 230, 230);

            for (int i = 0; i < TabCount; i++)
            {
                TabPage tp = TabPages[i];
                Rectangle clip = GetFixedTabRect(i);

                // 全宽的矩形，使各项紧密相连
                Rectangle itemRect = new Rectangle(
                    clip.X,
                    clip.Y,
                    clip.Width - 1, // 留出一点让给右侧分割线/列间分割线
                    clip.Height);

                bool selected = (i == SelectedIndex);
                float anim = (i < hoverProgress.Length) ? hoverProgress[i] : 0f;

                // ─── 背景 ───
                if (selected)
                {
                    // 选中项：纯白背景
                    using (var b = new SolidBrush(ItemSelectedBg))
                        g.FillRectangle(b, itemRect);
                    
                    // 高亮条
                    Rectangle bar = new Rectangle(itemRect.X, itemRect.Y, accentW, itemRect.Height);
                    using (var b = new SolidBrush(AccentColor))
                        g.FillRectangle(b, bar);
                }
                else if (anim > 0.01f)
                {
                    // 悬停：背景色变化
                    Color blended = LerpColor(SidebarBg, ItemHoverBg, anim);
                    using (var b = new SolidBrush(blended))
                        g.FillRectangle(b, itemRect);
                }

                // ─── 分割线 ───
                // 为非选中项或者所有项添加底部细线，分隔出“一个个悬浮窗”的感觉
                // 给选中项的上下方也保持分割会更有层次感
                if (i != TabCount - 1)
                {
                    using (var pen = new Pen(itemDividerColor))
                    {
                        // 分割线左右各留一点边距，显得更精致
                        g.DrawLine(pen, itemRect.X + paddingX, itemRect.Bottom - 1, itemRect.Right - paddingX, itemRect.Bottom - 1);
                    }
                }

                // ─── 文字 ───
                Color fg = selected ? TextSelected : LerpColor(TextNormal, TextSelected, anim * 0.4f);

                int textLeft = itemRect.X + paddingX + Dpi(2);
                int textWidth = itemRect.Width - paddingX - Dpi(4);

                string name = tp.Name ?? "";
                string subtitle = tp.Text ?? "";

                using (var sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Near;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.FormatFlags = StringFormatFlags.NoWrap;

                    if (!string.IsNullOrEmpty(subtitle))
                    {
                        // 双行布局：名称 + 类型
                        int titleH = (int)(itemRect.Height * 0.55);
                        int subH = itemRect.Height - titleH;
                        Rectangle nameRect = new Rectangle(textLeft, itemRect.Y, textWidth, titleH);
                        Rectangle subRect = new Rectangle(textLeft, itemRect.Y + titleH - Dpi(2), textWidth, subH);

                        sf.LineAlignment = StringAlignment.Far; // 主标题靠底部
                        using (var f = MakeFont(Font, 1.0f, selected ? FontStyle.Bold : FontStyle.Regular))
                        using (var b = new SolidBrush(fg))
                            g.DrawString(name, f, b, nameRect, sf);

                        sf.LineAlignment = StringAlignment.Near; // 副标题靠顶部
                        Color subFg = selected
                            ? TextSelected
                            : LerpColor(TextSubtitle, TextNormal, anim * 0.5f);
                        using (var f = MakeFont(Font, 0.85f, FontStyle.Regular))
                        using (var b = new SolidBrush(subFg))
                            g.DrawString(subtitle, f, b, subRect, sf);
                    }
                    else
                    {
                        // 单行布局
                        Rectangle textRect = new Rectangle(textLeft, itemRect.Y, textWidth, itemRect.Height);
                        sf.LineAlignment = StringAlignment.Center;
                        using (var f = MakeFont(Font, 1.0f, selected ? FontStyle.Bold : FontStyle.Regular))
                        using (var b = new SolidBrush(fg))
                            g.DrawString(name, f, b, textRect, sf);
                    }
                }
            }
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Invalidate();
        }

        #endregion

        #region 绘制辅助方法

        /// <summary>绘制圆角矩形填充</summary>
        private static void FillRoundedRect(Graphics g, Rectangle rect, int r, Color color)
        {
            using (var path = MakeRoundedRectPath(rect, r))
            using (var brush = new SolidBrush(color))
                g.FillPath(brush, path);
        }

        /// <summary>绘制选中项左侧的蓝色高亮条</summary>
        private void DrawAccentBar(Graphics g, Rectangle itemRect, int width)
        {
            int barH = itemRect.Height - Dpi(12);
            Rectangle bar = new Rectangle(
                itemRect.X + Dpi(1),
                itemRect.Y + (itemRect.Height - barH) / 2,
                width,
                barH);

            using (var path = MakeRoundedRectPath(bar, Dpi(2)))
            using (var brush = new SolidBrush(AccentColor))
                g.FillPath(brush, path);
        }

        /// <summary>生成圆角矩形路径</summary>
        private static GraphicsPath MakeRoundedRectPath(Rectangle rect, int r)
        {
            var path = new GraphicsPath();
            int d = Math.Min(r * 2, Math.Min(rect.Width, rect.Height));

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();

            return path;
        }

        /// <summary>颜色线性插值</summary>
        private static Color LerpColor(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        /// <summary>基于基准字体创建缩放后的字体</summary>
        private static Font MakeFont(Font baseFont, float scale, FontStyle style)
        {
            return new Font(baseFont.FontFamily, baseFont.Size * scale, style);
        }

        #endregion

        #region 资源清理

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animTimer?.Stop();
                animTimer?.Dispose();
                animTimer = null;
            }
            base.Dispose(disposing);
        }

        #endregion
    }
}