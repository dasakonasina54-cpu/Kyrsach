using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Kyrsach
{
    /// <summary>
    /// Форма "Учет товаров". Предназначена для просмотра, добавления, редактирования и удаления товаров.
    /// Доступна Товароведу и Администратору.
    /// </summary>
    public partial class AccountingForm : Form
    {
        // Переменные для пагинации (постраничного вывода)
        private int currentPage = 1; // Текущая страница
        private int pageSize = 10;   // Количество записей на одной странице
        private int totalPages = 0;  // Общее количество страниц

        public AccountingForm()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Загрузка формы. Настройка таблицы, ComboBox'ов и первичная загрузка данных.
        /// </summary>
        private void AccountingForm_Load(object sender, EventArgs e)
        {
            // Настройка внешнего вида таблицы DataGridView
            dataGridView1.AutoGenerateColumns = true; 
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;// Выделять всю строку
            dataGridView1.ReadOnly = true; // Запрет на редактирование ячеек напрямую
            dataGridView1.AllowUserToAddRows = false; // Убрать пустую строку внизу
            dataGridView1.RowHeadersVisible = false; // Скрыть заголовки строк (слева)
            dataGridView1.MultiSelect = false; // Разрешить выделять только одну строку
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill; // Растягивать колонки по ширине

            // Заполнение ComboBox'а сортировки
            comboBox1.Items.Clear();
            comboBox1.Items.AddRange(new object[] { "По дате", "По имени", "По цене" });
            comboBox1.SelectedIndex = 0;
            // Заполнение ComboBox'а статуса (фильтр наличия)
            comboBox2.Items.Clear();
            comboBox2.Items.AddRange(new object[] { "Все", "В наличии", "Нет в наличии" });
            comboBox2.SelectedIndex = 0;
            // Загрузка товаров в таблицу
            LoadProducts();
        }
        private void LoadProducts()
        {
            /// <summary>
            /// Загрузка списка товаров из базы данных с учетом поиска, фильтра и пагинации.
            /// </summary>
            try
            {
                // Получаем параметры фильтрации из элементов формы
                string search = textBox2.Text.Trim();
                string status = comboBox2.SelectedItem?.ToString() ?? "Все";
                string sort = comboBox1.SelectedItem?.ToString() ?? "По дате";
                // Получаем общее количество записей для пагинации
                int totalRecords = DbManager.GetProductsCount(search, status);
                totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);
                if (totalPages < 1) totalPages = 1;
                if (currentPage > totalPages) currentPage = totalPages;
                // Запрашиваем данные из базы
                DataTable dt = DbManager.GetProducts(currentPage, pageSize, search, status, sort);
                dataGridView1.DataSource = dt;
                // Скрываем техническую колонку ID
                if (dataGridView1.Columns["id"] != null)
                    dataGridView1.Columns["id"].Visible = false;
                // Задаем русские заголовки для колонок
                SetHeader("name", "Название");
                SetHeader("article", "Артикул");
                SetHeader("price", "Цена");
                SetHeader("stock_quantity", "Остаток");
                SetHeader("color", "Цвет");
                SetHeader("country", "Страна");
                // Применяем цветовую подсветку (нет в наличии - красный, мало - желтый)
                ApplyConditionalFormatting();

                // Обновляем кнопки страниц
                UpdatePagination();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        /// <summary>
        /// Вспомогательный метод для установки заголовка колонки.
        /// </summary>
        private void SetHeader(string col, string header)
        {
            if (dataGridView1.Columns[col] != null)
                dataGridView1.Columns[col].HeaderText = header;
        }

        /// <summary>
        /// Условное форматирование строк: 
        /// Красный - товара нет (0), 
        /// Желтый - товара мало (меньше 10), 
        /// Белый - товара достаточно.
        /// </summary>
        private void ApplyConditionalFormatting()
        {
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.Cells["stock_quantity"].Value == null) continue;
                int stock = Convert.ToInt32(row.Cells["stock_quantity"].Value);

                if (stock == 0)
                {
                    row.DefaultCellStyle.BackColor = Color.LightCoral;
                    row.DefaultCellStyle.ForeColor = Color.White;
                }
                else if (stock < 10)
                {
                    row.DefaultCellStyle.BackColor = Color.LightGoldenrodYellow;
                }
                else
                {
                    row.DefaultCellStyle.BackColor = Color.White;
                    row.DefaultCellStyle.ForeColor = Color.Black;
                }
            }
        }

        /// <summary>
        /// Обновление внешнего вида кнопок пагинации (1, 2, 3, 4, 5).
        /// Активная страница подсвечивается голубым.
        /// </summary>
        private void UpdatePagination()
        {
            Button[] buttons = { button8, button9, button10, button11, button12 };

            for (int i = 0; i < buttons.Length; i++)
            {
                int pageNum = i + 1;

                if (pageNum <= totalPages)
                {
                    buttons[i].Text = pageNum.ToString();
                    buttons[i].Visible = true;
                    buttons[i].Enabled = pageNum != currentPage;
                    buttons[i].BackColor = (pageNum == currentPage)
                        ? Color.LightBlue
                        : SystemColors.Control;
                }
                else
                {
                    buttons[i].Visible = false;
                }
            }
        }

        // --- Обработчики событий поиска и фильтрации ---
        private void textBox2_TextChanged(object sender, EventArgs e)
        {
            currentPage = 1; // При поиске сбрасываемся на 1-ю страницу
            LoadProducts();
        }

        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {
            currentPage = 1;
            LoadProducts();
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadProducts();
        }

        /// <summary>
        /// Кнопка "Очистить" (сброс фильтров).
        /// </summary>
        private void button7_Click(object sender, EventArgs e)
        {
            textBox2.Text = "";
            comboBox2.SelectedIndex = 0;
            comboBox1.SelectedIndex = 0;
            dateTimePicker1.Value = DateTime.Now;
            currentPage = 1;
            LoadProducts();
        }

        // --- Обработчики кнопок пагинации ---
        private void button8_Click(object sender, EventArgs e) 
        { 
            currentPage = 1; LoadProducts(); 
        }
        private void button9_Click(object sender, EventArgs e) 
        { 
            currentPage = 2; LoadProducts(); 
        }
        private void button10_Click(object sender, EventArgs e) 
        {
            currentPage = 3; LoadProducts(); 
        }
        private void button11_Click(object sender, EventArgs e) 
        { 
            currentPage = 4; LoadProducts();
        }
        private void button12_Click(object sender, EventArgs e) 
        { 
            currentPage = 5; LoadProducts(); 
        }
        /// <summary>
        /// Кнопка "Выход" - закрывает форму.
        /// </summary>
        private void button1_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        /// <summary>
        /// Кнопка "Добавить" (button13) - открывает форму добавления нового товара.
        /// </summary>

        private void button13_Click(object sender, EventArgs e) 
        {
            AddOrderForm addForm = new AddOrderForm();

            if (addForm.ShowDialog() == DialogResult.OK)
            {
                LoadProducts(); 
            }
        }

        /// <summary>
        /// Кнопка "Изменить" (button2) - открывает форму редактирования выбранного товара.
        /// </summary>
        private void button2_Click(object sender, EventArgs e) 
        {
            if (dataGridView1.SelectedRows.Count == 0)
            {
                MessageBox.Show("Выберите товар!");
                return;
            }

            int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["id"].Value);
            MessageBox.Show($"Выбран товар с ID = {id}.\nСоздайте форму ProductEditForm.",
                "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// Экспорт таблицы в CSV файл.
        /// </summary>
        private void button15_Click(object sender, EventArgs e) 
        {
            SaveFileDialog sfd = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = "Товары_" + DateTime.Now.ToString("yyyy-MM-dd") + ".csv"
            };

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    ExportToCsv(dataGridView1, sfd.FileName);
                    MessageBox.Show("Экспорт выполнен успешно!");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка экспорта: " + ex.Message);
                }
            }
        }

        /// <summary>
        /// Заглушка для импорта CSV (в текущей версии не реализовано).
        /// </summary>
        private void button14_Click(object sender, EventArgs e) 
        {
            MessageBox.Show("Функционал импорта CSV. Реализуйте чтение файла и вставку в БД.",
                "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// Вспомогательный метод для экспорта DataGridView в CSV.
        /// </summary>
        private void ExportToCsv(DataGridView dgv, string filePath)
        {
            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < dgv.Columns.Count; i++)
            {
                if (!dgv.Columns[i].Visible) continue;
                sb.Append(dgv.Columns[i].HeaderText);
                if (i < dgv.Columns.Count - 1) sb.Append(";");
            }
            sb.AppendLine();

            foreach (DataGridViewRow row in dgv.Rows)
            {
                for (int i = 0; i < dgv.Columns.Count; i++)
                {
                    if (!dgv.Columns[i].Visible) continue;

                    object value = row.Cells[i].Value;
                    string text = value == null ? "" : value.ToString().Replace(";", ",");
                    sb.Append(text);
                    if (i < dgv.Columns.Count - 1) sb.Append(";");
                }
                sb.AppendLine();
            }

            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
        }

        private void button8_Click_1(object sender, EventArgs e)
        {
            currentPage = 1; LoadProducts();
        }

        private void button9_Click_1(object sender, EventArgs e)
        {
            currentPage = 2; LoadProducts();
        }

        private void button10_Click_1(object sender, EventArgs e)
        {
            currentPage = 3; LoadProducts();
        }

        private void button11_Click_1(object sender, EventArgs e)
        {
            currentPage = 4; LoadProducts();
        }

        private void button12_Click_1(object sender, EventArgs e)
        {
            currentPage = 5; LoadProducts();
        }

        private void textBox2_TextChanged_1(object sender, EventArgs e)
        {
            currentPage = 1;
            LoadProducts();
        }

        private void comboBox1_SelectedIndexChanged_1(object sender, EventArgs e)
        {
            LoadProducts();
        }

        private void comboBox2_SelectedIndexChanged_1(object sender, EventArgs e)
        {
            currentPage = 1;
            LoadProducts();
        }

        private void dateTimePicker1_ValueChanged(object sender, EventArgs e)
        {

        }

        private void button7_Click_1(object sender, EventArgs e)
        {
            textBox2.Text = "";
            comboBox2.SelectedIndex = 0;
            comboBox1.SelectedIndex = 0;
            dateTimePicker1.Value = DateTime.Now;
            currentPage = 1;
            LoadProducts();
        }

        private void button14_Click_1(object sender, EventArgs e)
        {
            MessageBox.Show("Функционал импорта CSV. Реализуйте чтение файла и вставку в БД.",
               "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void button15_Click_1(object sender, EventArgs e)
        {
            SaveFileDialog sfd = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = "Товары_" + DateTime.Now.ToString("yyyy-MM-dd") + ".csv"
            };

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    ExportToCsv(dataGridView1, sfd.FileName);
                    MessageBox.Show("Экспорт выполнен успешно!");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка экспорта: " + ex.Message);
                }
            }
        }

        private void button2_Click_1(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0)
            {
                MessageBox.Show("Выберите товар для редактирования!");
                return;
            }

            int id = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["id"].Value);
            FormProductsEdit editForm = new FormProductsEdit(id);

            if (editForm.ShowDialog() == DialogResult.OK)
            {
                LoadProducts(); 
            }
        }

        /// <summary>
        /// Кнопка "Удалить" (btnDelete) - удаляет выбранный товар.
        /// Если товар уже есть в заказах, выдает предупреждение (защита внешнего ключа).
        /// </summary>
        private void btnDelete_Click(object sender, EventArgs e)
        {
            // Проверяем, выбран ли товар
            if (dataGridView1.SelectedRows.Count == 0)
            {
                MessageBox.Show("Выберите товар для удаления!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Получаем ID выбранного товара
            int productId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["id"].Value);
            string productName = dataGridView1.SelectedRows[0].Cells["name"].Value.ToString();

            // Подтверждение удаления
            DialogResult result = MessageBox.Show($"Вы уверены, что хотите удалить товар \"{productName}\"?",
                                                  "Подтверждение удаления",
                                                  MessageBoxButtons.YesNo,
                                                  MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                try
                {
                    // Вызываем метод удаления из DbManager
                    DbManager.DeleteProduct(productId);
                    MessageBox.Show("Товар удален!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadProducts(); // Обновляем таблицу
                }
                catch (Exception ex)
                {
                    if (ex.Message.Contains("foreign key constraint fails") || ex.Message.Contains("Cannot delete"))
                    {
                        MessageBox.Show("Невозможно удалить товар, так как он уже присутствует в заказах.\nУдаление заблокировано для сохранения истории продаж.",
                                        "Внимание",
                                        MessageBoxButtons.OK,
                                        MessageBoxIcon.Warning);
                    }
                    else
                    {
                        // Для остальных ошибок (например, нет связи с БД)
                        MessageBox.Show("Ошибка при удалении: " + ex.Message,
                                        "Ошибка",
                                        MessageBoxButtons.OK,
                                        MessageBoxIcon.Error);
                    }
                }
            }
        }
    }
}