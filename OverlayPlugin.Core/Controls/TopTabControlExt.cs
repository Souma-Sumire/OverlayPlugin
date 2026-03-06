using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RainbowMage.OverlayPlugin
{
    /// <summary>
    /// 横向顶部导航 TabControl，与 TabControlExt 共用同一套配色风格。
    /// 用于替换右侧各配置面板中的原生 TabControl。
    /// </summary>
    public class TopTabControlExt : TabControl
    {
        #region 配色（与 TabControlExt 保持一致）

        static readonly Color TabBarBg      = Color.FromArgb(243, 243, 243);  // 标签栏背景
        static readonly Color TabBarBorder  = Color.FromArgb(226, 226, 226);  // 标签栏底部分割线
        static readonly Color ItemHoverBg   = Color.FromArgb(234, 234, 234);  // 悬停背景
        static readonly Color ItemSelectedBg= Color.FromArgb(255, 255, 255);  // 选中背景
        static readonly Color AccentColor   = Color.FromArgb(0, 120, 215);    // 选中底部高亮条
        static readonly Color TextNormal    = Color.FromArgb(51, 51, 51);     // 普通文字
        static readonly Color TextSelected  = Color.FromArgb(0, 0, 0);        // 选中文字
        static readonly Color ContentBg     = SystemColors.ControlLightLight; // 内容区背景

        #endregion

        #region 状态

        int hoveredIndex = -1;
        float[] hoverProgress;
        Timer animTimer;

        #endregion

        public TopTabControlExt() : base()
        {
            Alignment = TabAlignment.Top;

            SetStyle(ControlStyles.AllPaintingInWmPaint, true);
            SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.UserPaint, true);

            DoubleBuffered = true;
            SizeMode = TabSizeMode.Normal;   // 让各标签宽度按文字自适应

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
            bool still = false;
            for (int i = 0; i < hoverProgress.Length && i < TabCount; i++)
            {
                float target = (i == hoveredIndex) ? 1f : 0f;
                float diff = target - hoverProgress[i];
                if (Math.Abs(diff) > 0.01f) { hoverProgress[i] += diff * 0.3f; still = true; }
                else hoverProgress[i] = target;
            }
            if (still) Invalidate();
            else animTimer.Stop();
        }

        private void EnsureProgressArray()
        {
            if (hoverProgress == null || hoverProgress.Length < TabCount)
                hoverProgress = new float[Math.Max(TabCount, 1)];
        }

        private int HitTestTab(Point pt)
        {
            for (int i = 0; i < TabCount; i++)
                if (GetTabRect(i).Contains(pt)) return i;
            return -1;
        }

        #endregion

        #region 绘制

        protected override void OnPaint(PaintEventArgs e)
        {
            EnsureProgressArray();

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // 整体用内容区背景打底
            g.Clear(ContentBg);

            if (TabCount == 0) return;

            // 标签栏高度从第一个 Tab 的矩形推算
            Rectangle firstTab = GetTabRect(0);
            int barHeight = firstTab.Bottom + 1;

            // 标签栏背景
            using (var b = new SolidBrush(TabBarBg))
                g.FillRectangle(b, 0, 0, Width, barHeight);

            // 标签栏底部分割线（整行）
            using (var p = new Pen(TabBarBorder))
                g.DrawLine(p, 0, barHeight - 1, Width, barHeight - 1);

            int accentH = 3; // 底部高亮条高度（像素）

            for (int i = 0; i < TabCount; i++)
            {
                TabPage tp = TabPages[i];
                Rectangle clip = GetTabRect(i);

                // 忽略 WinForms 给选中标签额外加的 2px，保持同高
                Rectangle itemRect = new Rectangle(clip.X, 0, clip.Width, barHeight);

                bool selected = (i == SelectedIndex);
                float anim = (i < hoverProgress.Length) ? hoverProgress[i] : 0f;

                // ─── 背景 ───
                if (selected)
                {
                    using (var b = new SolidBrush(ItemSelectedBg))
                        g.FillRectangle(b, itemRect);

                    // 底部高亮条
                    Rectangle bar = new Rectangle(itemRect.X, itemRect.Bottom - accentH, itemRect.Width, accentH);
                    using (var b = new SolidBrush(AccentColor))
                        g.FillRectangle(b, bar);
                }
                else if (anim > 0.01f)
                {
                    Color blended = LerpColor(TabBarBg, ItemHoverBg, anim);
                    using (var b = new SolidBrush(blended))
                        g.FillRectangle(b, itemRect);
                }

                // ─── 文字 ───
                Color fg = selected ? TextSelected : LerpColor(TextNormal, TextSelected, anim * 0.4f);

                using (var sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    sf.FormatFlags = StringFormatFlags.NoWrap;

                    // 文字区域：去掉底部高亮条的空间
                    Rectangle textRect = new Rectangle(
                        itemRect.X + 2,
                        itemRect.Y,
                        itemRect.Width - 4,
                        itemRect.Height - (selected ? accentH : 0));

                    using (var f = new Font(Font, selected ? FontStyle.Bold : FontStyle.Regular))
                    using (var b = new SolidBrush(fg))
                        g.DrawString(tp.Text, f, b, textRect, sf);
                }
            }
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Invalidate();
        }

        #endregion

        #region 辅助

        static Color LerpColor(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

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
