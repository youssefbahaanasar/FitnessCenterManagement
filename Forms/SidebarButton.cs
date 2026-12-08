using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace FitnessCenterManagement.Forms;

internal sealed class SidebarButton : Button
{
    private bool _isActive;
    private bool _isHovered;
    private bool _serverRunning;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsActive
    {
        get => _isActive;
        set { _isActive = value; Invalidate(); }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsLogout { get; set; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string IconName { get; set; } = "";

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ServerRunning
    {
        get => _serverRunning;
        set { _serverRunning = value; Invalidate(); }
    }

    protected override bool ShowFocusCues => false;

    public SidebarButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        FlatAppearance.MouseDownBackColor = Color.Transparent;
        UseVisualStyleBackColor = false;
        BackColor = Color.Transparent;
        ForeColor = Color.FromArgb(230, 236, 248);
        Font = new Font("Segoe UI Semibold", 10F, FontStyle.Regular);
        TextAlign = ContentAlignment.MiddleLeft;
        Padding = Padding.Empty;
        Size = new Size(206, 40);
        Margin = new Padding(12, 2, 12, 2);
        TabStop = false;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        UpdateStyles();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _isHovered = true;
        base.OnMouseEnter(e);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _isHovered = false;
        base.OnMouseLeave(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Parent?.BackColor ?? Color.FromArgb(11, 27, 58));

        Color fill = IsLogout
            ? (_isHovered ? Color.FromArgb(220, 38, 38) : Color.FromArgb(185, 28, 28))
            : IsActive ? Color.FromArgb(37, 99, 235)
            : _isHovered ? Color.FromArgb(20, 41, 90)
            : Color.Transparent;
        Color foreground = IsLogout || IsActive || _isHovered
            ? Color.White
            : Color.FromArgb(230, 236, 248);

        if (fill != Color.Transparent)
        {
            using GraphicsPath path = RoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), 8);
            using var brush = new SolidBrush(fill);
            graphics.FillPath(brush, path);
        }

        Rectangle iconBounds;
        int textX;
        if (IsLogout)
        {
            int measuredTextWidth = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
            int groupWidth = 20 + 10 + measuredTextWidth;
            int groupX = Math.Max(0, (Width - groupWidth) / 2);
            iconBounds = new Rectangle(groupX, (Height - 20) / 2, 20, 20);
            textX = groupX + 30;
        }
        else
        {
            iconBounds = new Rectangle(14, (Height - 20) / 2, 20, 20);
            textX = 46;
        }

        DrawIcon(graphics, IconName, iconBounds, foreground);

        int textRightPadding = !IsLogout && IconName == "server" ? 38 : 12;
        var textBounds = new Rectangle(textX, 0, Math.Max(0, Width - textX - textRightPadding), Height);
        TextRenderer.DrawText(graphics, Text, Font, textBounds, foreground,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);

        if (!IsLogout && IconName == "server") DrawServerStatusDot(graphics);
    }

    private void DrawServerStatusDot(Graphics graphics)
    {
        int x = Width - 24;
        int y = (Height - 10) / 2;
        Color dot = ServerRunning ? Color.FromArgb(34, 197, 94) : Color.FromArgb(100, 116, 139);
        if (ServerRunning)
        {
            using var glow = new SolidBrush(Color.FromArgb(64, 34, 197, 94));
            graphics.FillEllipse(glow, x - 3, y - 3, 16, 16);
        }
        using var brush = new SolidBrush(dot);
        graphics.FillEllipse(brush, x, y, 10, 10);
    }

    private static void DrawIcon(Graphics graphics, string icon, Rectangle bounds, Color color)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(color, 1.5F) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        float x = bounds.X, y = bounds.Y;
        void Line(float x1, float y1, float x2, float y2) => graphics.DrawLine(pen, x + x1, y + y1, x + x2, y + y2);
        void Circle(float cx, float cy, float diameter) => graphics.DrawEllipse(pen, x + cx, y + cy, diameter, diameter);
        void Round(float rx, float ry, float width, float height, float radius = 2)
        {
            using GraphicsPath path = RoundedPath(new RectangleF(x + rx, y + ry, width, height), radius);
            graphics.DrawPath(pen, path);
        }

        switch (icon)
        {
            case "gauge":
                graphics.DrawArc(pen, x + 2, y + 3, 16, 15, 180, 180);
                Line(2, 10.5F, 18, 10.5F); Line(10, 10, 14.5F, 5.5F); Circle(8.5F, 9, 3);
                break;
            case "users":
                Circle(3.5F, 3, 5); Circle(11.5F, 4, 4);
                graphics.DrawArc(pen, x + 1, y + 9, 10, 9, 180, 180);
                graphics.DrawArc(pen, x + 10, y + 9, 8, 8, 180, 180);
                break;
            case "dumbbell":
                Line(5, 10, 15, 10); Line(3, 6, 3, 14); Line(6, 7, 6, 13);
                Line(14, 7, 14, 13); Line(17, 6, 17, 14); Line(3, 10, 6, 10); Line(14, 10, 17, 10);
                break;
            case "id-card":
                Round(2, 4, 16, 12, 2);
                Circle(4, 7, 4); graphics.DrawArc(pen, x + 3, y + 10, 6, 5, 180, 180);
                Line(11, 7, 16, 7); Line(11, 10, 16, 10); Line(11, 13, 15, 13);
                break;
            case "repeat":
                graphics.DrawArc(pen, x + 3, y + 3, 13, 13, 210, 230);
                Line(13, 2, 17, 3); Line(17, 3, 16, 7);
                Line(7, 18, 3, 17); Line(3, 17, 4, 13);
                break;
            case "calendar-check":
                Round(3, 4, 14, 13, 2); Line(3, 8, 17, 8); Line(7, 2, 7, 6); Line(13, 2, 13, 6);
                Line(6, 12, 8, 14); Line(8, 14, 12, 10); break;
            case "chart-square":
                Round(2, 2, 16, 16, 2); Line(5, 15, 5, 11); Line(9, 15, 9, 8); Line(13, 15, 13, 5); break;
            case "shield-user":
                graphics.DrawPolygon(pen, new[] { new PointF(x + 10, y + 2), new PointF(x + 17, y + 5), new PointF(x + 16, y + 12), new PointF(x + 10, y + 18), new PointF(x + 4, y + 12), new PointF(x + 3, y + 5), new PointF(x + 10, y + 2) });
                Circle(8, 6, 4); graphics.DrawArc(pen, x + 6, y + 10, 8, 5, 180, 180); break;
            case "server":
                Round(2, 2, 16, 7, 2); Round(2, 11, 16, 7, 2);
                Circle(4, 4, 2); Circle(4, 13, 2); Line(9, 5, 15, 5); Line(9, 14, 15, 14); break;
            case "network":
                Line(10, 4, 4, 14); Line(10, 4, 16, 14); Line(4, 14, 16, 14);
                Circle(7, 1, 6); Circle(1, 12, 6); Circle(13, 12, 6); break;
            case "logout":
                Line(10, 3, 16, 3); Line(16, 3, 16, 17); Line(16, 17, 10, 17); Line(10, 3, 10, 8); Line(10, 12, 10, 17);
                Line(2, 10, 12, 10); Line(8, 6, 12, 10); Line(12, 10, 8, 14); break;
        }
    }

    private static GraphicsPath RoundedPath(Rectangle bounds, int radius) => RoundedPath((RectangleF)bounds, radius);

    internal static GraphicsPath RoundedPath(RectangleF bounds, float radius)
    {
        var path = new GraphicsPath();
        float diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        var arc = new RectangleF(bounds.X, bounds.Y, diameter, diameter);
        path.AddArc(arc, 180, 90);
        arc.X = bounds.Right - diameter; path.AddArc(arc, 270, 90);
        arc.Y = bounds.Bottom - diameter; path.AddArc(arc, 0, 90);
        arc.X = bounds.X; path.AddArc(arc, 90, 90);
        path.CloseFigure();
        return path;
    }
}

internal class BufferedPanel : Panel
{
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public SidebarButton? ActiveSidebarButton { get; set; }

    public BufferedPanel() => DoubleBuffered = true;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (ActiveSidebarButton is not { IsActive: true } active || active.IsDisposed) return;
        Point origin = PointToClient(active.PointToScreen(Point.Empty));
        float y = origin.Y + (active.Height - 24) / 2F;
        using GraphicsPath path = SidebarButton.RoundedPath(new RectangleF(0, y, 3, 24), 1.5F);
        using var brush = new SolidBrush(Color.FromArgb(59, 130, 246));
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.FillPath(brush, path);
    }
}

internal sealed class BufferedFlowLayoutPanel : FlowLayoutPanel
{
    public BufferedFlowLayoutPanel() => DoubleBuffered = true;
}
