namespace StockManager.Forms;

public class DashboardPanel : UserControl
{
    private Label _lblTotal = null!;
    private Label _lblLow   = null!;
    private Label _lblValue = null!;

    public DashboardPanel()
    {
        Padding = new Padding(20);
        BuildUI();
        LoadStats();
    }

    private void BuildUI()
    {
        var title = new Label
        {
            Text = "Сводка по складу",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(20, 20)
        };

        _lblTotal = MakeStatLabel("Товаров всего:",      new Point(20, 70));
        _lblLow   = MakeStatLabel("Мало на складе:",     new Point(20, 110));
        _lblValue = MakeStatLabel("Стоимость склада:",   new Point(20, 150));

        Controls.Add(title);
    }

    private Label MakeStatLabel(string caption, Point location)
    {
        var cap = new Label
        {
            Text = caption,
            Font = new Font("Segoe UI", 10),
            AutoSize = true,
            Location = location
        };

        var val = new Label
        {
            Text = "...",
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(location.X + 180, location.Y)
        };

        Controls.Add(cap);
        Controls.Add(val);
        return val;
    }

    public void LoadStats()
    {
        var (total, low, value) = Program.Db.GetDashboardStats();
        _lblTotal.Text = total.ToString();
        _lblLow.Text   = low.ToString();
        _lblValue.Text = value.ToString("N0") + " руб.";
    }
}
