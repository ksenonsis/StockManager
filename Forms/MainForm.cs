using StockManager.Models;

namespace StockManager.Forms;

public class MainForm : Form
{
    private TabControl _tabs = null!;
    private DashboardPanel _dashboard = null!;
    private ProductsPanel _products = null!;
    private SuppliersPanel _suppliers = null!;
    private CategoriesPanel _categories = null!;
    private MovementsPanel _movements = null!;

    public MainForm()
    {
        Text = "Управление складом";
        Size = new Size(950, 620);
        MinimumSize = new Size(800, 500);
        StartPosition = FormStartPosition.CenterScreen;

        BuildUI();
    }

    private void BuildUI()
    {
        _tabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10)
        };

        _dashboard  = new DashboardPanel();
        _products   = new ProductsPanel();
        _suppliers  = new SuppliersPanel();
        _categories = new CategoriesPanel();
        _movements  = new MovementsPanel();

        AddTab("Главная",    _dashboard);
        AddTab("Товары",     _products);
        AddTab("Поставщики", _suppliers);
        AddTab("Категории",  _categories);
        AddTab("Движение",   _movements);

        _tabs.SelectedIndexChanged += (_, _) =>
        {
            if (_tabs.SelectedTab?.Tag is IRefreshable r) r.Refresh();
            if (_tabs.SelectedIndex == 0) _dashboard.LoadStats();
        };

        Controls.Add(_tabs);
    }

    private void AddTab(string text, Control content)
    {
        var page = new TabPage(text) { Tag = content as IRefreshable };
        content.Dock = DockStyle.Fill;
        page.Controls.Add(content);
        _tabs.TabPages.Add(page);
    }
}

public interface IRefreshable { new void Refresh(); }
