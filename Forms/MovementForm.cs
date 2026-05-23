using StockManager.Models;

namespace StockManager.Forms;

public class MovementForm : Form
{
    private readonly Product      _product;
    private readonly MovementType _type;

    private NumericUpDown _qty   = null!;
    private NumericUpDown _price = null!;
    private ComboBox      _supplier = null!;
    private TextBox       _note  = null!;

    public MovementForm(Product product, MovementType type)
    {
        _product = product;
        _type    = type;

        Text = type == MovementType.In
            ? $"Приход — {product.Name}"
            : $"Расход — {product.Name}";

        Size = new Size(380, 280);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        BuildUI();
    }

    private void BuildUI()
    {
        int y = 12;

        // Текущий остаток
        Controls.Add(new Label
        {
            Text = $"Текущий остаток: {_product.Quantity} {_product.Unit}",
            Left = 12, Top = y, AutoSize = true,
            Font = new Font("Segoe UI", 10, FontStyle.Italic),
            ForeColor = Color.Gray
        });
        y += 34;

        _qty   = AddField("Количество:",       ref y, new NumericUpDown { Minimum = 1, Maximum = 999_999, Value = 1 });
        _price = AddField("Цена за ед. (руб.):", ref y, new NumericUpDown { Maximum = 9_999_999, DecimalPlaces = 2, Value = _product.Price });

        if (type == MovementType.In)
        {
            _supplier = AddField("Поставщик:", ref y,
                new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
            _supplier.Items.Add(new Supplier { Id = 0, Name = "— не указан —" });
            foreach (var s in Program.Db.GetSuppliers()) _supplier.Items.Add(s);
            _supplier.SelectedIndex = 0;
        }

        _note = AddField("Примечание:", ref y, new TextBox());

        var btnOk     = new Button { Text = "Провести", Left = 170, Top = y + 10, Width = 90, Height = 28, DialogResult = DialogResult.OK };
        var btnCancel = new Button { Text = "Отмена",   Left = 268, Top = y + 10, Width = 80, Height = 28, DialogResult = DialogResult.Cancel };

        btnOk.Click += OnConfirm;
        Controls.Add(btnOk);
        Controls.Add(btnCancel);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }

    private T AddField<T>(string label, ref int y, T control) where T : Control
    {
        Controls.Add(new Label { Text = label, Left = 12, Top = y + 4, Width = 140, AutoSize = false });
        control.Left = 158; control.Top = y; control.Width = 200;
        control.Font = new Font("Segoe UI", 10);
        Controls.Add(control);
        y += 34;
        return control;
    }

    private MovementType type => _type;

    private void OnConfirm(object? s, EventArgs e)
    {
        int qty = (int)_qty.Value;

        if (_type == MovementType.Out && qty > _product.Quantity)
        {
            MessageBox.Show($"Нельзя списать {qty} — на складе только {_product.Quantity} {_product.Unit}.",
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.None;
            return;
        }

        Program.Db.AddMovement(new StockMovement
        {
            ProductId  = _product.Id,
            Type       = _type,
            Quantity   = qty,
            UnitPrice  = _price.Value,
            SupplierId = _type == MovementType.In ? (_supplier?.SelectedItem as Supplier)?.Id : null,
            Note       = _note.Text.Trim()
        });
    }
}
