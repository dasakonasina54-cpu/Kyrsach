using MySql.Data.MySqlClient;
using NetOffice.VBIDEApi;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace Kyrsach
{
    /// <summary>
    /// Класс DbManager (Менеджер базы данных).
    /// Содержит все методы для работы с БД MySQL: авторизация, получение данных, 
    /// добавление, редактирование и удаление записей, работа с картинками и отчетами.
    /// </summary>

    public class DbManager
    {
        // Строка подключения к базе данных. Загружается из настроек (App.config или Properties.Settings)
        public static string connStr = "";

        /// <summary>
        /// Загрузка параметров подключения из настроек проекта (Properties.Settings).
        /// </summary>
        public static void LoadConfig()
        {
            // Читаем настройки из свойств проекта
            string host = Properties.Settings.Default.host;
            string db = Properties.Settings.Default.database;
            string user = Properties.Settings.Default.uid;
            string pass = Properties.Settings.Default.pwd;

            // Собираем строку подключения
            connStr = $"server={host};database={db};uid={user};pwd={pass};";
        }
        public static string[] GetLogins()
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    string sql = "SELECT login FROM users";
                    MySqlCommand cmd = new MySqlCommand(sql, conn);

                    List<string> logins = new List<string>();
                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            logins.Add(reader["login"].ToString());
                        }
                    }
                    return logins.ToArray();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка загрузки логинов: " + ex.Message);
            }
        }

        /// <summary>
        /// Проверка логина и пароля. Возвращает роль пользователя (admin, manager, seller) или null, если вход не удался.
        /// </summary>
        public static string Authenticate(string login, string password)
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    // Связываем таблицу users с таблицей roles, чтобы получить текстовое название роли
                    string sql = @"SELECT r.role_name 
                                   FROM users u 
                                   JOIN roles r ON u.role_id = r.role_id 
                                   WHERE u.login = @login AND u.pass = @pass";

                    MySqlCommand cmd = new MySqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@login", login);
                    // Хешируем введенный пароль и передаем хеш
                    cmd.Parameters.AddWithValue("@pass", HashPassword(password));

                    object result = cmd.ExecuteScalar();
                    return result?.ToString();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка авторизации: " + ex.Message);
            }
        }

        /// <summary>
        /// Получение списка заказов с пагинацией и фильтрами (поиск, статус).
        /// </summary>
        public static DataTable GetOrders(int page, int pageSize, string searchText = "", string status = "")
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();

                    string sql = @"
                        SELECT 
                            r.receipts_id AS '№ Чека',
                            r.sale_date AS 'Дата',
                            u.full_name AS 'Продавец',
                            r.customer_name AS 'Клиент',
                            r.total_amount AS 'Сумма',
                            CASE 
                                WHEN r.total_amount > 10000 THEN 'Крупный'
                                ELSE 'Обычный'
                            END AS 'Статус'
                        FROM receipts r
                        LEFT JOIN users u ON r.seller_id = u.user_id
                        WHERE 1=1 ";

                    if (!string.IsNullOrEmpty(searchText))
                        sql += " AND (r.customer_name LIKE @search OR u.full_name LIKE @search) ";

                    if (!string.IsNullOrEmpty(status) && status != "Все")
                        sql += " AND CASE WHEN r.total_amount > 10000 THEN 'Крупный' ELSE 'Обычный' END = @status ";

                    sql += " ORDER BY r.sale_date DESC LIMIT @offset, @pageSize";

                    MySqlCommand cmd = new MySqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@search", "%" + searchText + "%");
                    cmd.Parameters.AddWithValue("@status", status);
                    cmd.Parameters.AddWithValue("@offset", (page - 1) * pageSize);
                    cmd.Parameters.AddWithValue("@pageSize", pageSize);

                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    return dt;
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка загрузки заказов: " + ex.Message);
            }
        }


        /// <summary>
        /// Получение общего количества заказов (для пагинации).
        /// </summary>
        public static int GetOrdersCount(string searchText = "", string status = "")
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    string sql = "SELECT COUNT(*) FROM receipts r LEFT JOIN users u ON r.seller_id = u.user_id WHERE 1=1 ";

                    if (!string.IsNullOrEmpty(searchText))
                        sql += " AND (r.customer_name LIKE @search OR u.full_name LIKE @search) ";
                    if (!string.IsNullOrEmpty(status) && status != "Все")
                        sql += " AND CASE WHEN r.total_amount > 10000 THEN 'Крупный' ELSE 'Обычный' END = @status ";

                    MySqlCommand cmd = new MySqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@search", "%" + searchText + "%");
                    cmd.Parameters.AddWithValue("@status", status);

                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// Получение данных из справочников (страны, материалы, категории и т.д.).
        /// </summary>
        public static DataTable GetReferenceData(string tableName, string searchColumn, string searchText = "")
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    string[] allowedTables = { "categories", "material", "colors", "patterns", "countries", "diopters", "lens_colors", "product_types" };
                    if (Array.IndexOf(allowedTables, tableName) < 0)
                        throw new Exception("Недопустимая таблица");

                    string sql = $"SELECT * FROM {tableName}";

                    if (!string.IsNullOrEmpty(searchText))
                        sql += $" WHERE {searchColumn} LIKE @search";

                    MySqlCommand cmd = new MySqlCommand(sql, conn);
                    if (!string.IsNullOrEmpty(searchText))
                        cmd.Parameters.AddWithValue("@search", "%" + searchText + "%");

                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    return dt;
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Ошибка загрузки {tableName}: " + ex.Message);
            }
        }

        /// <summary>
        /// Добавление новой записи в справочник.
        /// </summary>
        public static void AddReferenceItem(string tableName, string nameColumn, string nameValue,
            string descColumn = null, string descValue = null)
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();

                    string sql;
                    MySqlCommand cmd;

                    if (descColumn != null)
                    {
                        sql = $"INSERT INTO {tableName} ({nameColumn}, {descColumn}) VALUES (@name, @desc)";
                        cmd = new MySqlCommand(sql, conn);
                        cmd.Parameters.AddWithValue("@name", nameValue);
                        cmd.Parameters.AddWithValue("@desc", descValue ?? "");
                    }
                    else
                    {
                        sql = $"INSERT INTO {tableName} ({nameColumn}) VALUES (@name)";
                        cmd = new MySqlCommand(sql, conn);
                        cmd.Parameters.AddWithValue("@name", nameValue);
                    }

                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка добавления: " + ex.Message);
            }
        }

        /// <summary>
        /// Обновление записи в справочнике.
        /// </summary>
        public static void UpdateReferenceItem(string tableName, string idColumn, int id,
            string nameColumn, string nameValue, string descColumn = null, string descValue = null)
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();

                    string sql;
                    MySqlCommand cmd;

                    if (descColumn != null)
                    {
                        sql = $"UPDATE {tableName} SET {nameColumn} = @name, {descColumn} = @desc WHERE {idColumn} = @id";
                        cmd = new MySqlCommand(sql, conn);
                        cmd.Parameters.AddWithValue("@name", nameValue);
                        cmd.Parameters.AddWithValue("@desc", descValue ?? "");
                        cmd.Parameters.AddWithValue("@id", id);
                    }
                    else
                    {
                        sql = $"UPDATE {tableName} SET {nameColumn} = @name WHERE {idColumn} = @id";
                        cmd = new MySqlCommand(sql, conn);
                        cmd.Parameters.AddWithValue("@name", nameValue);
                        cmd.Parameters.AddWithValue("@id", id);
                    }

                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка обновления: " + ex.Message);
            }
        }

        /// <summary>
        /// Удаление записи из справочника.
        /// </summary>
        public static void DeleteReferenceItem(string tableName, string idColumn, int id)
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    string sql = $"DELETE FROM {tableName} WHERE {idColumn} = @id";
                    MySqlCommand cmd = new MySqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка удаления: " + ex.Message);
            }
        }

        /// <summary>
        /// Получение списка пользователей с поиском по ФИО и фильтром по роли.
        /// </summary>
        public static DataTable GetUsers(string searchText = "", string role = "")
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    // Выводим название роли под псевдонимом "role", чтобы DataGridView не сломался
                    string sql = @"SELECT u.user_id, u.full_name, u.email, u.phone, u.login, u.pass, r.role_name AS role 
                                   FROM users u 
                                   JOIN roles r ON u.role_id = r.role_id 
                                   WHERE 1=1 ";

                    if (!string.IsNullOrEmpty(searchText))
                        sql += " AND u.full_name LIKE @search ";

                    if (!string.IsNullOrEmpty(role) && role != "Все")
                        sql += " AND r.role_name = @role ";

                    sql += " ORDER BY u.user_id";

                    MySqlCommand cmd = new MySqlCommand(sql, conn);
                    if (!string.IsNullOrEmpty(searchText))
                        cmd.Parameters.AddWithValue("@search", "%" + searchText + "%");
                    if (!string.IsNullOrEmpty(role) && role != "Все")
                        cmd.Parameters.AddWithValue("@role", role);

                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    return dt;
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка загрузки пользователей: " + ex.Message);
            }
        }

        /// <summary>
        /// Удаление пользователя по ID.
        /// </summary>
        public static void DeleteUser(int userId)
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    string sql = "DELETE FROM users WHERE user_id = @id";
                    MySqlCommand cmd = new MySqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@id", userId);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Ошибка удаления пользователя: " + ex.Message);
            }
        }

        /// <summary>
        /// Получение списка товаров с пагинацией, поиском, фильтром по статусу и сортировкой.
        /// </summary>
        public static DataTable GetProducts(int page, int pageSize, string searchText = "", string status = "", string sortOrder = "По дате")
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    // Обязательно добавляем image_path, чтобы работали картинки
                    string sql = @"SELECT id, name, description, article, manufacturer, price, stock_quantity, color, country, image_path, category_id 
               FROM products WHERE 1=1 ";

                    if (!string.IsNullOrEmpty(searchText))
                        sql += " AND name LIKE @search ";

                    if (status == "В наличии")
                        sql += " AND stock_quantity > 0 ";
                    else if (status == "Нет в наличии")
                        sql += " AND stock_quantity = 0 ";

                    switch (sortOrder)
                    {
                        case "По имени": sql += " ORDER BY name ASC "; break;
                        case "По цене": sql += " ORDER BY price DESC "; break;
                        default: sql += " ORDER BY id DESC "; break;
                    }

                    sql += " LIMIT @offset, @pageSize";

                    MySqlCommand cmd = new MySqlCommand(sql, conn);
                    if (!string.IsNullOrEmpty(searchText))
                        cmd.Parameters.AddWithValue("@search", "%" + searchText + "%");
                    cmd.Parameters.AddWithValue("@offset", (page - 1) * pageSize);
                    cmd.Parameters.AddWithValue("@pageSize", pageSize);

                    MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    return dt;
                }
            }
            catch (Exception ex) { throw new Exception("Ошибка загрузки товаров: " + ex.Message); }
        }

        /// <summary>
        /// Получение общего количества товаров (для пагинации).
        /// </summary>
        public static int GetProductsCount(string searchText = "", string status = "")
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    string sql = "SELECT COUNT(*) FROM products WHERE 1=1 ";

                    if (!string.IsNullOrEmpty(searchText))
                        sql += " AND name LIKE @search ";
                    if (status == "В наличии")
                        sql += " AND stock_quantity > 0 ";
                    else if (status == "Нет в наличии")
                        sql += " AND stock_quantity = 0 ";

                    MySqlCommand cmd = new MySqlCommand(sql, conn);
                    if (!string.IsNullOrEmpty(searchText))
                        cmd.Parameters.AddWithValue("@search", "%" + searchText + "%");

                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// Получение пользователя по ID (для формы редактирования).
        /// </summary>
        public static DataTable GetUserById(int userId)
        {
            DataTable dt = new DataTable();
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                // Запрос к таблице users, а не products!
                string sql = "SELECT * FROM users WHERE user_id = @id";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", userId);
                MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                adapter.Fill(dt);
            }
            return dt;
        }

        /// <summary>
        /// Обновление данных пользователя.
        /// </summary>
        public static void UpdateUser(int userId, string fullName, string email, string phone, string login, string pass, string roleName)
        {
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                // 1. Получаем ID роли
                string roleQuery = "SELECT role_id FROM roles WHERE role_name = @roleName";
                MySqlCommand roleCmd = new MySqlCommand(roleQuery, conn);
                roleCmd.Parameters.AddWithValue("@roleName", roleName);
                object result = roleCmd.ExecuteScalar();
                int roleId = Convert.ToInt32(result);

                // 2. Обновляем пользователя
                string sql = "UPDATE users SET full_name=@name, email=@email, phone=@phone, login=@login, pass=@pass, role_id=@roleId WHERE user_id=@id";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", userId);
                cmd.Parameters.AddWithValue("@name", fullName);
                cmd.Parameters.AddWithValue("@email", email);
                cmd.Parameters.AddWithValue("@phone", phone);
                cmd.Parameters.AddWithValue("@login", login);
                cmd.Parameters.AddWithValue("@pass", pass);
                cmd.Parameters.AddWithValue("@roleId", roleId);
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Добавление нового пользователя.
        /// </summary>
        public static void AddUser(string fullName, string email, string phone, string login, string pass, string roleName)
        {
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();

                // 1. Получаем ID роли по её текстовому названию
                string roleQuery = "SELECT role_id FROM roles WHERE role_name = @roleName";
                MySqlCommand roleCmd = new MySqlCommand(roleQuery, conn);
                roleCmd.Parameters.AddWithValue("@roleName", roleName);
                object result = roleCmd.ExecuteScalar();
                int roleId = Convert.ToInt32(result);

                // 2. Вставляем пользователя с найденным ID
                string sql = "INSERT INTO users (full_name, email, phone, login, pass, role_id) VALUES (@name, @email, @phone, @login, @pass, @roleId)";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@name", fullName);
                cmd.Parameters.AddWithValue("@email", email);
                cmd.Parameters.AddWithValue("@phone", phone);
                cmd.Parameters.AddWithValue("@login", login);
                cmd.Parameters.AddWithValue("@pass", pass);
                cmd.Parameters.AddWithValue("@roleId", roleId);
                cmd.ExecuteNonQuery();
            }
        }

        // =========================================================
        // РЕАЛЬНЫЕ МЕТОДЫ ДЛЯ ТОВАРОВ
        // =========================================================
        /// <summary>
        /// Получение товара по ID (для формы редактирования).
        /// </summary>

        public static DataTable GetProductById(int id)
        {
            DataTable dt = new DataTable();
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT * FROM products WHERE id = @id";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", id);
                MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                adapter.Fill(dt);
            }
            return dt;
        }
        /// <summary>
        /// Добавление нового товара в БД.
        /// </summary>
        public static void AddProduct(string name, string desc, string article, string manufacturer,
                                      string country, decimal width, decimal length, string material,
                                      string pattern, string color, decimal price, int stock, int categoryId,
                                      string imagePath, string productType)
        {
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                string sql = @"INSERT INTO products (name, description, article, manufacturer, country, width, length, material, pattern, color, price, stock_quantity, category_id, image_path, product_type) 
                               VALUES (@name, @desc, @article, @man, @country, @width, @length, @mat, @pat, @color, @price, @stock, @catId, @img, @type)";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@name", name); cmd.Parameters.AddWithValue("@desc", desc);
                cmd.Parameters.AddWithValue("@article", article); cmd.Parameters.AddWithValue("@man", manufacturer);
                cmd.Parameters.AddWithValue("@country", country); cmd.Parameters.AddWithValue("@width", width);
                cmd.Parameters.AddWithValue("@length", length); cmd.Parameters.AddWithValue("@mat", material);
                cmd.Parameters.AddWithValue("@pat", pattern); cmd.Parameters.AddWithValue("@color", color);
                cmd.Parameters.AddWithValue("@price", price); cmd.Parameters.AddWithValue("@stock", stock);
                cmd.Parameters.AddWithValue("@catId", categoryId);
                cmd.Parameters.AddWithValue("@img", string.IsNullOrEmpty(imagePath) ? (object)DBNull.Value : imagePath);
                cmd.Parameters.AddWithValue("@type", productType);
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Обновление данных товара.
        /// </summary>
        public static void UpdateProduct(int id, string name, string desc, string article, string manufacturer,
                                         string country, decimal width, decimal length, string material,
                                         string pattern, string color, decimal price, int stock, int categoryId,
                                         string imagePath, string productType)
        {
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                // Если картинка есть, добавляем её в SET. Если нет - не трогаем.
                string sql = @"UPDATE products SET name=@name, description=@desc, article=@article, manufacturer=@man, 
                               country=@country, width=@width, length=@length, material=@mat, pattern=@pat, color=@color, 
                               price=@price, stock_quantity=@stock, category_id=@catId, product_type=@type";

                if (!string.IsNullOrEmpty(imagePath))
                    sql += ", image_path=@img";

                sql += " WHERE id=@id"; // WHERE всегда должен быть в конце!

                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@name", name);
                cmd.Parameters.AddWithValue("@desc", desc);
                cmd.Parameters.AddWithValue("@article", article);
                cmd.Parameters.AddWithValue("@man", manufacturer);
                cmd.Parameters.AddWithValue("@country", country);
                cmd.Parameters.AddWithValue("@width", width);
                cmd.Parameters.AddWithValue("@length", length);
                cmd.Parameters.AddWithValue("@mat", material);
                cmd.Parameters.AddWithValue("@pat", pattern);
                cmd.Parameters.AddWithValue("@color", color);
                cmd.Parameters.AddWithValue("@price", price);
                cmd.Parameters.AddWithValue("@stock", stock);
                cmd.Parameters.AddWithValue("@catId", categoryId);
                cmd.Parameters.AddWithValue("@type", productType);

                if (!string.IsNullOrEmpty(imagePath))
                    cmd.Parameters.AddWithValue("@img", imagePath);

                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Сохранение картинки в папку Images и возврат относительного пути.
        /// Если файл больше 1 МБ, он автоматически сжимается.
        /// </summary>
        public static string SaveImage(string sourcePath)
        {
            if (string.IsNullOrEmpty(sourcePath) || !System.IO.File.Exists(sourcePath))
                return "";

            string imagesFolder = System.IO.Path.Combine(System.Windows.Forms.Application.StartupPath, "Images");
            if (!System.IO.Directory.Exists(imagesFolder))
                System.IO.Directory.CreateDirectory(imagesFolder);

            // --- ШАГ 1: ПРОВЕРКА РАЗМЕРА И СЖАТИЕ ---
            System.IO.FileInfo fileInfo = new System.IO.FileInfo(sourcePath);
            long maxSize = 1024 * 1024; // 1 Мегабайт

            // Генерируем УНИКАЛЬНОЕ имя для файла
            string newFileName = Guid.NewGuid().ToString() + ".jpg"; // Всегда сохраняем в jpg (даже если сжатия не было, это безопасно)
            string destPath = System.IO.Path.Combine(imagesFolder, newFileName);

            if (fileInfo.Length > maxSize)
            {
                // Если файл большой - сжимаем и сохраняем сразу под новым именем
                using (System.Drawing.Image originalImage = System.Drawing.Image.FromFile(sourcePath))
                {
                    int newWidth = originalImage.Width;
                    int newHeight = originalImage.Height;

                    if (newWidth > 1000 || newHeight > 1000)
                    {
                        double ratio = Math.Min(1000.0 / newWidth, 1000.0 / newHeight);
                        newWidth = (int)(newWidth * ratio);
                        newHeight = (int)(newHeight * ratio);
                    }

                    using (System.Drawing.Bitmap newImage = new System.Drawing.Bitmap(newWidth, newHeight))
                    {
                        using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(newImage))
                        {
                            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                            g.DrawImage(originalImage, 0, 0, newWidth, newHeight);
                        }

                        System.Drawing.Imaging.ImageCodecInfo[] codecs = System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders();
                        System.Drawing.Imaging.ImageCodecInfo jpgCodec = codecs.FirstOrDefault(c => c.FormatID == System.Drawing.Imaging.ImageFormat.Jpeg.Guid);

                        if (jpgCodec != null)
                        {
                            using (System.Drawing.Imaging.EncoderParameters parameters = new System.Drawing.Imaging.EncoderParameters(1))
                            {
                                parameters.Param[0] = new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 80L);
                                newImage.Save(destPath, jpgCodec, parameters);
                            }
                        }
                        else
                        {
                            newImage.Save(destPath, System.Drawing.Imaging.ImageFormat.Jpeg);
                        }
                    }
                }
            }
            else
            {
                // Если файл маленький - просто копируем его с новым именем
                // Но чтобы сохранить расширение (если это png), можно взять расширение оригинала
                string ext = System.IO.Path.GetExtension(sourcePath);
                if (string.IsNullOrEmpty(ext)) ext = ".jpg";

                // Перегенерируем имя с правильным расширением
                newFileName = Guid.NewGuid().ToString() + ext;
                destPath = System.IO.Path.Combine(imagesFolder, newFileName);

                System.IO.File.Copy(sourcePath, destPath, true);
            }

            // Возвращаем относительный путь для сохранения в БД
            return System.IO.Path.Combine("Images", newFileName);
        }

        /// <summary>
        /// Получение суммы выручки за период (для отчета).
        /// </summary>
        public static decimal GetRevenue(DateTime dateFrom, DateTime dateTo)
        {
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                // DATE() берет только дату, игнорируя время
                string sql = "SELECT SUM(total_amount) FROM receipts WHERE DATE(sale_date) BETWEEN DATE(@from) AND DATE(@to)";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@from", dateFrom);
                cmd.Parameters.AddWithValue("@to", dateTo);
                object result = cmd.ExecuteScalar();
                return result != DBNull.Value ? Convert.ToDecimal(result) : 0;
            }
        }

        /// <summary>
        /// Получение количества заказов за период (для отчета).
        /// </summary>

        public static int GetOrdersCountByDate(DateTime dateFrom, DateTime dateTo)
        {
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT COUNT(*) FROM receipts WHERE DATE(sale_date) BETWEEN DATE(@from) AND DATE(@to)";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@from", dateFrom);
                cmd.Parameters.AddWithValue("@to", dateTo);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        /// <summary>
        /// Получение состава конкретного заказа по его ID (для формы "Все заказы").
        /// </summary>
        public static DataTable GetReceiptItems(int receiptId)
        {
            DataTable dt = new DataTable();
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                // Возвращаем чистые названия колонок: name, quantity, price_per_unit
                string sql = @"SELECT p.name, ri.quantity, ri.price_per_unit 
                               FROM receipt_items ri
                               JOIN products p ON ri.product_id = p.id
                               WHERE ri.receipt_id = @id";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", receiptId);
                MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                adapter.Fill(dt);
            }
            return dt;
        }

        /// <summary>
        /// Получение ID и ФИО пользователя по логину (для сохранения данных авторизации).
        /// </summary>
        public static DataTable GetUserByLogin(string login)
        {
            DataTable dt = new DataTable();
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                string sql = "SELECT user_id, full_name FROM users WHERE login = @login";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@login", login);
                MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                adapter.Fill(dt);
            }
            return dt;
        }

        /// <summary>
        /// Удаление товара по ID.
        /// </summary>
        public static void DeleteProduct(int productId)
        {
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                string sql = "DELETE FROM products WHERE id = @id";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@id", productId);
                cmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// Хеширование пароля с помощью алгоритма SHA256.
        /// </summary>
        public static string HashPassword(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(bytes);
            }
        }

        // Запись акта списания в БД
        public static void AddWriteOff(int userId, int productId, int quantity, string reason, decimal totalCost)
        {
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                string sql = "INSERT INTO write_offs (user_id, product_id, quantity, reason, total_cost) VALUES (@uid, @pid, @qty, @reason, @cost)";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@uid", userId);
                cmd.Parameters.AddWithValue("@pid", productId);
                cmd.Parameters.AddWithValue("@qty", quantity);
                cmd.Parameters.AddWithValue("@reason", reason);
                cmd.Parameters.AddWithValue("@cost", totalCost);
                cmd.ExecuteNonQuery();
            }
        }

        public static void UpdateStock(int productId, int changeQty)
        {
            using (MySqlConnection conn = new MySqlConnection(connStr))
            {
                conn.Open();
                string sql = "UPDATE products SET stock_quantity = stock_quantity + @change WHERE id = @id";
                MySqlCommand cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@change", changeQty); // -qty для списания
                cmd.Parameters.AddWithValue("@id", productId);
                cmd.ExecuteNonQuery();
            }
        }

    }
}