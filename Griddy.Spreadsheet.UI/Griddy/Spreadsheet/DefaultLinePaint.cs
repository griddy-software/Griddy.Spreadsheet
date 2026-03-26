using System.Drawing.Drawing2D;

namespace Griddy.Spreadsheet;

internal sealed class DefaultLinePaint
{
	public DefaultLinePaint()
	{
	}

	public static void DrawLine(Graphics g, Pen pen, Point p1, Point p2)
	{
		g.DrawLine(pen, p1, p2);
	}
	public static void DrawLine(Graphics g, Pen pen, int x1, int y1, int x2, int y2)
	{
		g.DrawLine(pen, x1, y1, x2, y2);
	}
	public static void DrawLine(Graphics g, Pen pen, float x1, float y1, float x2, float y2)
	{
		g.DrawLine(pen, x1, y1, x2, y2);
	}
	public static void DrawLine(Graphics g, Pen pen, double x1, double y1, double x2, double y2)
	{
		g.DrawLine(pen, (float)x1, (float)y1, (float)x2, (float)y2);
	}
	public static void DrawLine(Graphics g, Pen pen, PointF p1, PointF p2)
	{
		g.DrawLine(pen, p1, p2);
	}
	public static void DrawLine(Graphics g, X1LineStyle xlLineStyle, Pen pen, Point p1, Point p2)
	{
		switch (xlLineStyle)
		{
			case X1LineStyle.xlLineStyleNone:
				break;
			case X1LineStyle.xlContinuous:
				DrawContinuous(g, pen, p1, p2);
				break;
			case X1LineStyle.xlDashDot:
				DrawDashDot(g, pen, p1, p2);
				break;
			case X1LineStyle.xlDash:
				DrawDash(g, pen, p1, p2);
				break;
			case X1LineStyle.xlDot:
				DrawDot(g, pen, p1, p2);
				break;
			case X1LineStyle.xlDashDotDot:
				DrawDashDotDot(g, pen, p1, p2);
				break;
			case X1LineStyle.xlDouble:
				DrawDouble(g, pen, p1, p2); // 画双线
				break;
			case X1LineStyle.xlSlantDashDot:
				DrawSlantDashDot(g, pen, p1, p2);
				break;
			default:
				DrawContinuous(g, pen, p1, p2);
				break;
		}
	}
	private static void DrawDashDotDot(Graphics g, Pen pen, Point p1, Point p2)
	{
		pen.DashStyle = DashStyle.DashDotDot;
		
		g.DrawLine(pen, p1, p2);
	}
	/// <summary>
	/// 画双线
	/// </summary>

	public static void DrawDouble(Graphics g, Pen pen, Point p1, Point p2, int lineSpacing = 3)
	{
		// 计算两点之间的距离
		//float distance = (float)Math.Sqrt(Math.Pow(p2.X - p1.X, 2) + Math.Pow(p2.Y - p1.Y, 2));

		// 计算线的方向向量
		float dx = p2.X - p1.X;
		float dy = p2.Y - p1.Y;

		// 归一化方向向量
		float length = (float)Math.Sqrt(dx * dx + dy * dy);
		dx /= length;
		dy /= length;

		// 计算双线的偏移量，考虑 Pen 的宽度
		int offset = (int)((lineSpacing + pen.Width) / 2);

		// 计算双线的起点和终点
		Point p1_1 = new Point(p1.X - (int)(offset * dy), p1.Y + (int)(offset * dx));
		Point p2_1 = new Point(p2.X - (int)(offset * dy), p2.Y + (int)(offset * dx));
		
		Point p1_2 = new Point(p1.X + (int)(offset * dy), p1.Y - (int)(offset * dx));
		Point p2_2 = new Point(p2.X + (int)(offset * dy), p2.Y - (int)(offset * dx));
		
		// 绘制双线
		g.DrawLine(pen, p1_1, p2_1);
		g.DrawLine(pen, p1_2, p2_2);
	}
	/// <summary>
	/// 画斜线 
	/// </summary>
	private static void DrawSlantDashDot(Graphics g, Pen pen, Point p1, Point p2)
	{
		pen.DashStyle = DashStyle.Custom;
		pen.DashPattern = new float[] { 2, 2, 2, 2 };
		g.DrawLine(pen, p1, p2);
	}
	/// 画实线 continuous line
	private static void DrawContinuous(Graphics g, Pen pen, Point p1, Point p2)
	{
		pen.DashStyle = DashStyle.Solid;
		g.DrawLine(pen, p1, p2);
	}
	/// <summary>
	/// 画点划相间线
	/// </summary>
	/// <param name="g"></param>
	/// <param name="pen"></param>
	/// <param name="p1"></param>
	/// <param name="p2"></param>
	private static void DrawDashDot(Graphics g, Pen pen, Point p1, Point p2)
	{
		pen.DashStyle = DashStyle.DashDot;
		g.DrawLine(pen, p1, p2);
	}
	/// <summary>
	/// 画虚线 dashed line
	/// </summary>
	/// <param name="g"></param>
	/// <param name="pen"></param>
	/// <param name="p1"></param>
	/// <param name="p2"></param>
	private static void DrawDash(Graphics g, Pen pen, Point p1, Point p2)
	{
		pen.DashStyle = DashStyle.Dash;
		g.DrawLine(pen, p1, p2);
	}

	private static void DrawDot(Graphics g, Pen pen, Point p1, Point p2)
	{
		pen.DashStyle = DashStyle.Dot;
		g.DrawLine(pen, p1, p2);
	}
}