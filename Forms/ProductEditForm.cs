using StockManager.Models;

namespace StockManager.Forms;

public class ProductEditForm : Form
{
    private readonly Product? _product;

    private TextBox        _name    = null!;
    private TextBox        _desc    = null!;
    private TextBox        _unit    = null!;
    private NumericUpDown  _price   = null!;
    private NumericUpDown  _qty     = null!;
    private NumericUpDown  _minQty  = null!;
    private ComboBox       _category = null!;
    private ComboBox       _supplier = null!;

    public ProductEditForm(Product? product)
    {
        _product = product;
        Text = product == null ? "Новый товар" : "Редактировать товар";
        Size = new Size(420, 400);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        BuildUI();
        LoadLookups();
        if (product != null) FillForm(product);
    }

    private void BuildUI()
    {
        int y = 12;

        _name     = AddField("Название:",     ref y, new TextBox());
        _category = AddField("Категория:",    ref y, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        _supplier = AddField("Поставщик:",    ref y, new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        _price    = AddField("Цена (руб.):",  ref y, new NumericUpDown { Maximum = 9_999_999, DecimalPlaces = 2 });
        _qty      = AddField("Количество:",   ref y, new NumericUpDown { Maximum = 999_999 });
        _minQty   = AddField("Мин. кол-во:", ref y, new NumericUpDown { Maximum = 999_999 });
        _unit     = AddField("Ед. изм.:",     ref y, new TextBox { Text = "шт" });
        _desc     = AddField("Описание:",     ref y, new TextBox());

        var btnSave   = new Button { Text = "Сохранить", Left = 220, Top = y + 10, Width = 90, Height = 28, DialogResult = DialogResult.OK };
        var btnCancel = new Button { Text = "Отмена",    Left = 318, Top = y + 10, Width = 80, Height = 28, DialogResult = DialogResult.Cancel };

        btnSave.Click += OnSave;

        Controls.Add(btnSave);
        Controls.Add(btnCancel);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
    }

    private T AddField<T>(string label, ref int y, T control) where T : Control
    {
        Controls.Add(new Label { Text = label, Left = 12, Top = y + 4, Width = 110, AutoSize = false });
        control.Left = 128; control.Top = y; control.Width = 260;
        control.Font = new Font("Segoe UI", 10);
        Controls.Add(control);
        y += 34;
        return control;
    }

    private void LoadLookups()
    {
        _category.Items.Add(new Category { Id = 0, Name = "— не выбрано —" });
        foreach (var c in Program.Db.GetCategories()) _category.Items.Add(c);
        _category.SelectedIndex = 0;

        _supplier.Items.Add(new Supplier { Id = 0, Name = "— не выбрано —" });
        foreach (var s in Program.Db.GetSuppliers()) _supplier.Items.Add(s);
        _supplier.SelectedIndex = 0;
    }

    private void FillForm(Product p)
    {
        _name.Text   = p.Name;
        _desc.Text   = p.Description ?? "";
        _price.Value = p.Price;
        _qty.Value   = p.Quantity;
        _minQty.Value = p.MinQuantity;
        _unit.Text   = p.Unit;

        for (int i = 0; i < _category.Items.Count; i++)
            if ((_category.Items[i] as Category)?.Id == p.CategoryId) { _category.SelectedIndex = i; break; }

        for (int i = 0; i < _supplier.Items.Count; i++)
            if ((_supplier.Items[i] as Supplier)?.Id == p.SupplierId) { _supplier.SelectedIndex = i; break; }
    }

    private void OnSave(object? s, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_name.Text))
        {
            MessageBox.Show("Введите название товара.");
            DialogResult = DialogResult.None;
            return;
        }

        Program.Db.SaveProduct(new Product
        {
            Id          = _product?.Id ?? 0,
            Name        = _name.Text.Trim(),
            Description = _desc.Text.Trim(),
            CategoryId  = (_category.SelectedItem as Category)?.Id ?? 0,
            SupplierId  = (_supplier.SelectedItem as Supplier)?.Id ?? 0,
            Price       = _price.Value,
            Quantity    = (int)_qty.Value,
            MinQuantity = (int)_minQty.Value,
            Unit        = string.IsNullOrWhiteSpace(_unit.Text) ? "шт" : _unit.Text.Trim()
        });
    }
}
