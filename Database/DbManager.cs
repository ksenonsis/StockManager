using Microsoft.Data.Sqlite;
using StockManager.Models;

namespace StockManager.Database;

public class DbManager
{
    private readonly string _connectionString;

    public DbManager(string dbPath)
    {
        _connectionString = $"Data Source={dbPath}";
        Initialize();
    }

    private void Initialize()
    {
        using var con = Connect();
        con.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = @"
            PRAGMA foreign_keys = ON;

            CREATE TABLE IF NOT EXISTS categories (
                id          INTEGER PRIMARY KEY AUTOINCREMENT,
                name        TEXT NOT NULL UNIQUE,
                description TEXT
            );

            CREATE TABLE IF NOT EXISTS suppliers (
                id             INTEGER PRIMARY KEY AUTOINCREMENT,
                name           TEXT NOT NULL,
                contact_person TEXT,
                phone          TEXT,
                email          TEXT,
                address        TEXT
            );

            CREATE TABLE IF NOT EXISTS products (
                id           INTEGER PRIMARY KEY AUTOINCREMENT,
                name         TEXT NOT NULL,
                description  TEXT,
                category_id  INTEGER REFERENCES categories(id),
                supplier_id  INTEGER REFERENCES suppliers(id),
                price        REAL NOT NULL DEFAULT 0,
                quantity     INTEGER NOT NULL DEFAULT 0,
                min_quantity INTEGER NOT NULL DEFAULT 0,
                unit         TEXT NOT NULL DEFAULT 'шт'
            );

            CREATE TABLE IF NOT EXISTS stock_movements (
                id          INTEGER PRIMARY KEY AUTOINCREMENT,
                product_id  INTEGER NOT NULL REFERENCES products(id),
                type        INTEGER NOT NULL,
                quantity    INTEGER NOT NULL,
                unit_price  REAL NOT NULL DEFAULT 0,
                supplier_id INTEGER REFERENCES suppliers(id),
                note        TEXT,
                moved_at    TEXT NOT NULL DEFAULT (datetime('now','localtime'))
            );
        ";
        cmd.ExecuteNonQuery();
        SeedDefaults(con);
    }

    private static void SeedDefaults(SqliteConnection con)
    {
        using var check = con.CreateCommand();
        check.CommandText = "SELECT COUNT(*) FROM categories";
        if ((long)(check.ExecuteScalar() ?? 0L) > 0) return;

        using var seed = con.CreateCommand();
        seed.CommandText = @"
            -- Категории
            INSERT INTO categories (name) VALUES
                ('Электроника'),
                ('Мебель'),
                ('Инструменты'),
                ('Канцелярия'),
                ('Прочее');

            -- Поставщики
            INSERT INTO suppliers (name, contact_person, phone, email) VALUES
                ('ООО ТехноСнаб',   'Иванов Иван',    '+7-999-100-0001', 'ivanov@technosnab.ru'),
                ('ИП Петров',       'Петров Сергей',  '+7-999-200-0002', 'petrov@mail.ru'),
                ('ЗАО Мегасклад',   'Сидорова Анна',  '+7-999-300-0003', 'info@megasklad.ru');

            -- Товары
            INSERT INTO products (name, description, category_id, supplier_id, price, quantity, min_quantity, unit) VALUES
                ('Ноутбук Lenovo',      'Офисный ноутбук 15.6',    1, 1, 55000, 12,  3,  'шт'),
                ('Мышь беспроводная',   'USB, 1600 dpi',             1, 1,  1200, 45,  10, 'шт'),
                ('Клавиатура USB',      'Мембранная, русская',       1, 1,   900, 30,  10, 'шт'),
                ('Монитор 24',         'Full HD, IPS матрица',      1, 1, 18000,  8,  2,  'шт'),
                ('Сетевой фильтр',      'На 5 розеток, 1.8 м',      1, 2,   850, 20,  5,  'шт'),
                ('Стол компьютерный',   'ДСП, 120х60 см',            2, 3,  7500,  5,  1,  'шт'),
                ('Кресло офисное',      'Регулируемое, ткань',       2, 3, 11000,  4,  1,  'шт'),
                ('Тумба под стол',      'На колёсиках, 3 ящика',    2, 3,  4200,  6,  2,  'шт'),
                ('Перфоратор Bosch',    '800 Вт, SDS-plus',          3, 2, 9800,   3,  1,  'шт'),
                ('Набор отвёрток',      '12 предметов, CrV',         3, 2,  650,  25,  5,  'шт'),
                ('Рулетка 5 м',         'С фиксатором',              3, 2,  280,  40,  10, 'шт'),
                ('Бумага А4',           '80 г/м², 500 листов',       4, 1,  450, 100,  20, 'пачка'),
                ('Ручка шариковая',     'Синяя, 0.7 мм',             4, 1,   25, 200,  50, 'шт'),
                ('Папка-скоросшиватель','Пластиковая, А4',            4, 1,   80,  80,  20, 'шт'),
                ('Степлер',             '26/6, на 20 листов',        4, 2,  320,  15,  3,  'шт');

            -- Несколько записей движения (чтобы вкладка Движение не была пустой)
            INSERT INTO stock_movements (product_id, type, quantity, unit_price, supplier_id, note) VALUES
                (1,  1, 12, 55000, 1, 'Начальный приход'),
                (2,  1, 45,  1200, 1, 'Начальный приход'),
                (3,  1, 30,   900, 1, 'Начальный приход'),
                (4,  1,  8, 18000, 1, 'Начальный приход'),
                (5,  1, 20,   850, 2, 'Начальный приход'),
                (6,  1,  5,  7500, 3, 'Начальный приход'),
                (7,  1,  4, 11000, 3, 'Начальный приход'),
                (9,  1,  3,  9800, 2, 'Начальный приход'),
                (12, 1,100,   450, 1, 'Начальный приход'),
                (13, 1,200,    25, 1, 'Начальный приход'),
                (2,  2,  5,  1200, NULL, 'Выдано в офис 101'),
                (3,  2,  3,   900, NULL, 'Выдано в офис 205'),
                (12, 2, 10,   450, NULL, 'Выдано на кухню'),
                (13, 2, 30,    25, NULL, 'Выдано сотрудникам');
        ";
        seed.ExecuteNonQuery();
    }

    private SqliteConnection Connect() => new(_connectionString);

    // ── CATEGORIES ────────────────────────────────────────────────────────────

    public List<Category> GetCategories()
    {
        var list = new List<Category>();
        using var con = Connect();
        con.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT id, name, description FROM categories ORDER BY name";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Category { Id = r.GetInt32(0), Name = r.GetString(1), Description = r.IsDBNull(2) ? null : r.GetString(2) });
        return list;
    }

    public void SaveCategory(Category cat)
    {
        using var con = Connect();
        con.Open();
        using var cmd = con.CreateCommand();
        if (cat.Id == 0)
        {
            cmd.CommandText = "INSERT INTO categories (name, description) VALUES ($n, $d)";
        }
        else
        {
            cmd.CommandText = "UPDATE categories SET name=$n, description=$d WHERE id=$id";
            cmd.Parameters.AddWithValue("$id", cat.Id);
        }
        cmd.Parameters.AddWithValue("$n", cat.Name);
        cmd.Parameters.AddWithValue("$d", (object?)cat.Description ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public void DeleteCategory(int id)
    {
        using var con = Connect();
        con.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "DELETE FROM categories WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    // ── SUPPLIERS ─────────────────────────────────────────────────────────────

    public List<Supplier> GetSuppliers()
    {
        var list = new List<Supplier>();
        using var con = Connect();
        con.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "SELECT id, name, contact_person, phone, email, address FROM suppliers ORDER BY name";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Supplier
            {
                Id = r.GetInt32(0), Name = r.GetString(1),
                ContactPerson = r.IsDBNull(2) ? null : r.GetString(2),
                Phone = r.IsDBNull(3) ? null : r.GetString(3),
                Email = r.IsDBNull(4) ? null : r.GetString(4),
                Address = r.IsDBNull(5) ? null : r.GetString(5)
            });
        return list;
    }

    public void SaveSupplier(Supplier s)
    {
        using var con = Connect();
        con.Open();
        using var cmd = con.CreateCommand();
        if (s.Id == 0)
            cmd.CommandText = "INSERT INTO suppliers (name, contact_person, phone, email, address) VALUES ($n,$cp,$ph,$em,$ad)";
        else
        {
            cmd.CommandText = "UPDATE suppliers SET name=$n, contact_person=$cp, phone=$ph, email=$em, address=$ad WHERE id=$id";
            cmd.Parameters.AddWithValue("$id", s.Id);
        }
        cmd.Parameters.AddWithValue("$n", s.Name);
        cmd.Parameters.AddWithValue("$cp", (object?)s.ContactPerson ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$ph", (object?)s.Phone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$em", (object?)s.Email ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$ad", (object?)s.Address ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public void DeleteSupplier(int id)
    {
        using var con = Connect();
        con.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "DELETE FROM suppliers WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    // ── PRODUCTS ──────────────────────────────────────────────────────────────

    public List<Product> GetProducts(string? search = null, int categoryId = 0)
    {
        var list = new List<Product>();
        using var con = Connect();
        con.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = @"
            SELECT p.id, p.name, p.description, p.category_id, COALESCE(c.name,'—'),
                   p.supplier_id, COALESCE(s.name,'—'), p.price, p.quantity, p.min_quantity, p.unit
            FROM products p
            LEFT JOIN categories c ON c.id = p.category_id
            LEFT JOIN suppliers  s ON s.id = p.supplier_id
            WHERE ($search IS NULL OR p.name LIKE '%'||$search||'%')
              AND ($cat = 0 OR p.category_id = $cat)
            ORDER BY p.name";
        cmd.Parameters.AddWithValue("$search", (object?)search ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$cat", categoryId);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Product
            {
                Id = r.GetInt32(0), Name = r.GetString(1), Description = r.IsDBNull(2) ? null : r.GetString(2),
                CategoryId = r.IsDBNull(3) ? 0 : r.GetInt32(3), CategoryName = r.GetString(4),
                SupplierId = r.IsDBNull(5) ? 0 : r.GetInt32(5), SupplierName = r.GetString(6),
                Price = r.GetDecimal(7), Quantity = r.GetInt32(8), MinQuantity = r.GetInt32(9),
                Unit = r.GetString(10)
            });
        return list;
    }

    public void SaveProduct(Product p)
    {
        using var con = Connect();
        con.Open();
        using var cmd = con.CreateCommand();
        if (p.Id == 0)
            cmd.CommandText = @"INSERT INTO products (name,description,category_id,supplier_id,price,quantity,min_quantity,unit)
                                VALUES ($n,$d,$cid,$sid,$pr,$qty,$mq,$u)";
        else
        {
            cmd.CommandText = @"UPDATE products SET name=$n,description=$d,category_id=$cid,supplier_id=$sid,
                                price=$pr,quantity=$qty,min_quantity=$mq,unit=$u WHERE id=$id";
            cmd.Parameters.AddWithValue("$id", p.Id);
        }
        cmd.Parameters.AddWithValue("$n", p.Name);
        cmd.Parameters.AddWithValue("$d", (object?)p.Description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$cid", p.CategoryId == 0 ? DBNull.Value : p.CategoryId);
        cmd.Parameters.AddWithValue("$sid", p.SupplierId == 0 ? DBNull.Value : p.SupplierId);
        cmd.Parameters.AddWithValue("$pr", p.Price);
        cmd.Parameters.AddWithValue("$qty", p.Quantity);
        cmd.Parameters.AddWithValue("$mq", p.MinQuantity);
        cmd.Parameters.AddWithValue("$u", p.Unit);
        cmd.ExecuteNonQuery();
    }

    public void DeleteProduct(int id)
    {
        using var con = Connect();
        con.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "DELETE FROM stock_movements WHERE product_id=$id; DELETE FROM products WHERE id=$id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    // ── STOCK MOVEMENTS ───────────────────────────────────────────────────────

    public List<StockMovement> GetMovements(int productId = 0, int limit = 200)
    {
        var list = new List<StockMovement>();
        using var con = Connect();
        con.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = @"
            SELECT m.id, m.product_id, p.name, m.type, m.quantity, m.unit_price,
                   m.supplier_id, COALESCE(s.name,''), m.note, m.moved_at
            FROM stock_movements m
            JOIN products p ON p.id = m.product_id
            LEFT JOIN suppliers s ON s.id = m.supplier_id
            WHERE ($pid = 0 OR m.product_id = $pid)
            ORDER BY m.moved_at DESC LIMIT $lim";
        cmd.Parameters.AddWithValue("$pid", productId);
        cmd.Parameters.AddWithValue("$lim", limit);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new StockMovement
            {
                Id = r.GetInt32(0), ProductId = r.GetInt32(1), ProductName = r.GetString(2),
                Type = (MovementType)r.GetInt32(3), Quantity = r.GetInt32(4), UnitPrice = r.GetDecimal(5),
                SupplierId = r.IsDBNull(6) ? null : r.GetInt32(6),
                SupplierName = r.IsDBNull(7) ? null : r.GetString(7),
                Note = r.IsDBNull(8) ? null : r.GetString(8),
                MovedAt = DateTime.Parse(r.GetString(9))
            });
        return list;
    }

    public void AddMovement(StockMovement m)
    {
        using var con = Connect();
        con.Open();
        using var tx = con.BeginTransaction();
        try
        {
            using var ins = con.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = @"INSERT INTO stock_movements (product_id,type,quantity,unit_price,supplier_id,note)
                                VALUES ($pid,$t,$qty,$up,$sid,$note)";
            ins.Parameters.AddWithValue("$pid", m.ProductId);
            ins.Parameters.AddWithValue("$t", (int)m.Type);
            ins.Parameters.AddWithValue("$qty", m.Quantity);
            ins.Parameters.AddWithValue("$up", m.UnitPrice);
            ins.Parameters.AddWithValue("$sid", (object?)m.SupplierId ?? DBNull.Value);
            ins.Parameters.AddWithValue("$note", (object?)m.Note ?? DBNull.Value);
            ins.ExecuteNonQuery();

            using var upd = con.CreateCommand();
            upd.Transaction = tx;
            upd.CommandText = m.Type == MovementType.In
                ? "UPDATE products SET quantity = quantity + $qty WHERE id=$pid"
                : "UPDATE products SET quantity = MAX(0, quantity - $qty) WHERE id=$pid";
            upd.Parameters.AddWithValue("$qty", m.Quantity);
            upd.Parameters.AddWithValue("$pid", m.ProductId);
            upd.ExecuteNonQuery();

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    // ── STATS ─────────────────────────────────────────────────────────────────

    public (int totalProducts, int lowStock, decimal totalValue) GetDashboardStats()
    {
        using var con = Connect();
        con.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = @"
            SELECT COUNT(*),
                   SUM(CASE WHEN quantity <= min_quantity AND min_quantity > 0 THEN 1 ELSE 0 END),
                   SUM(quantity * price)
            FROM products";
        using var r = cmd.ExecuteReader();
        if (r.Read())
            return (r.GetInt32(0), r.IsDBNull(1) ? 0 : r.GetInt32(1), r.IsDBNull(2) ? 0 : r.GetDecimal(2));
        return (0, 0, 0);
    }
}
