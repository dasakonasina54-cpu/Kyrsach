using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Kyrsach
{
    /// <summary>
    /// Форма "Все заказы". Предназначена для просмотра истории заказов, фильтрации, 
    /// просмотра состава заказа и формирования отчетов в Word.
    /// Доступна Администратору и Товароведу.
    /// </summary>
    public partial class AllOrdersForm : Form
    {
        private int currentPage = 1;
        private int pageSize = 10;
        private int totalPages = 0;

        public AllOrdersForm()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Загрузка формы. Настройка таблиц, ComboBox'ов и первичная загрузка данных.
        /// </summary>
        private void AllOrdersForm_Load(object sender, EventArgs e)
        {
            SetupDataGridView();

            // НАСТРОЙКА ТАБЛИЦЫ ДЛЯ СОСТАВА ЗАКАЗА
            dgvOrderDetails.AutoGenerateColumns = true;
            dgvOrderDetails.ReadOnly = true;
            dgvOrderDetails.AllowUserToAddRows = false;
            dgvOrderDetails.RowHeadersVisible = false;
            dgvOrderDetails.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            comboBox2.Items.Clear();
            comboBox2.Items.AddRange(new string[] { "Все", "Обычный", "Крупный" });
            comboBox2.SelectedIndex = 0;

            LoadOrders();
        }

        /// <summary>
        /// Настройка внешнего вида главной таблицы заказов.
        /// </summary>
        private void SetupDataGridView()
        {
            dataGridView1.AutoGenerateColumns = true;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.ReadOnly = true;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.RowHeadersVisible = false;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        /// <summary>
        /// Загрузка списка заказов из базы данных с учетом поиска, фильтра и пагинации.
        /// </summary>
        private void LoadOrders()
        {
            try
            {
                // Получаем параметры фильтрации
                string search = textBox2.Text.Trim();
                string status = comboBox2.SelectedItem?.ToString() ?? "Все";
                // Получаем общее количество записей для пагинации
                int totalRecords = DbManager.GetOrdersCount(search, status);
                totalPages = (int)Math.Ceiling((double)totalRecords / pageSize);
                if (totalPages < 1) totalPages = 1;
                // Корректировка текущей страницы, чтобы не выйти за границы
                if (currentPage > totalPages) currentPage = totalPages;
                if (currentPage < 1) currentPage = 1;
                // Запрашиваем данные из базы
                DataTable dt = DbManager.GetOrders(currentPage, pageSize, search, status);
                dataGridView1.DataSource = dt;
                // Применяем цветовую подсветку (крупные заказы - красным)
                ApplyConditionalFormatting();
                // Обновляем кнопки страниц
                UpdatePaginationButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        /// <summary>
        /// Условное форматирование: крупные заказы (сумма > 10000) подсвечиваются красным.
        /// </summary>
        private void ApplyConditionalFormatting()
        {
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.Cells["Сумма"].Value != null)
                {
                    decimal sum = Convert.ToDecimal(row.Cells["Сумма"].Value);
                    if (sum > 10000)
                    {
                        row.DefaultCellStyle.BackColor = Color.MistyRose; 
                        row.DefaultCellStyle.ForeColor = Color.DarkRed;
                    }
                }

                if (row.Cells["Продавец"].Value == DBNull.Value || string.IsNullOrEmpty(row.Cells["Продавец"].Value.ToString()))
                {
                    row.Cells["Продавец"].Style.BackColor = Color.LightGray;
                }
            }
        }

        /// <summary>
        /// Обновление внешнего вида кнопок пагинации (1, 2, 3, 4, 5).
        /// </summary>
        private void UpdatePaginationButtons()
        {
            Button[] pageButtons = { button8, button9, button10, button11, button12 };

            for (int i = 0; i < pageButtons.Length; i++)
            {
                int pageNum = i + 1;
                if (pageNum <= totalPages)
                {
                    pageButtons[i].Text = pageNum.ToString();
                    pageButtons[i].Visible = true;
                    pageButtons[i].Enabled = (pageNum != currentPage); 
                }
                else
                {
                    pageButtons[i].Visible = false;
                }
            }
        }

        // --- Обработчики кнопок пагинации ---
        private void button8_Click(object sender, EventArgs e) { currentPage = 1; LoadOrders(); }
        private void button9_Click(object sender, EventArgs e) { currentPage = 2; LoadOrders(); }
        private void button10_Click(object sender, EventArgs e) { currentPage = 3; LoadOrders(); }
        private void button11_Click(object sender, EventArgs e) { currentPage = 4; LoadOrders(); }
        private void button12_Click(object sender, EventArgs e) { currentPage = 5; LoadOrders(); }

        /// <summary>
        /// Поиск по клиенту или продавцу (живой поиск).
        /// </summary>
        private void textBox2_TextChanged(object sender, EventArgs e)
        {
            currentPage = 1;
            LoadOrders();
        }

        /// <summary>
        /// Кнопка "Очистить" (сброс фильтров).
        /// </summary>
        private void button7_Click(object sender, EventArgs e)
        {
            textBox2.Text = "";
            comboBox2.SelectedIndex = 0;
            dateTimePicker1.Value = DateTime.Now;
            currentPage = 1;
            LoadOrders();
        }

        /// <summary>
        /// Смена фильтра по статусу.
        /// </summary>
        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {
            currentPage = 1;
            LoadOrders();
        }

        /// <summary>
        /// Кнопка "Выход" - закрывает форму.
        /// </summary>
        private void button1_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void button8_Click_1(object sender, EventArgs e)
        {
            currentPage = 1; LoadOrders();
        }

        private void button9_Click_1(object sender, EventArgs e)
        {
            currentPage = 2; LoadOrders();
        }

        private void button10_Click_1(object sender, EventArgs e)
        {
            currentPage = 3; LoadOrders();
        }

        private void button11_Click_1(object sender, EventArgs e)
        {
            currentPage = 4; LoadOrders();
        }

        private void button12_Click_1(object sender, EventArgs e)
        {
            currentPage = 5; LoadOrders();
        }

        private void textBox2_TextChanged_1(object sender, EventArgs e)
        {
            currentPage = 1;
            LoadOrders();
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void comboBox2_SelectedIndexChanged_1(object sender, EventArgs e)
        {
            currentPage = 1;
            LoadOrders();
        }

        private void button7_Click_1(object sender, EventArgs e)
        {
            textBox2.Text = "";
            comboBox2.SelectedIndex = 0;
            dateTimePicker1.Value = DateTime.Now;
            currentPage = 1;
            LoadOrders();
        }

        /// <summary>
        /// КНОПКА "ФОРМИРОВАНИЕ ЧЕКА" - генерирует Word-документ для выбранного заказа.
        /// </summary>

        private void button14_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0) { MessageBox.Show("Выберите заказ!"); return; }
            int receiptId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["№ Чека"].Value);

            WordExportForm exportForm = new WordExportForm();
            exportForm.GenerateReceiptFromDb(receiptId); 
        }

        /// <summary>
        /// КНОПКА "ФОРМИРОВАНИЕ ОТЧЕТА" - генерирует Word-документ с общей выручкой за период.
        /// </summary>
        private void button15_Click(object sender, EventArgs e)
        {
            WordExportForm exportForm = new WordExportForm();
            exportForm.GenerateReport(dateTimePicker2.Value, dateTimePicker3.Value);

        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            this.Close();
        }

        private void txtPrice_KeyPress(object sender, KeyPressEventArgs e)
        {

        }

        /// <summary>
        /// Клик по строке в таблице заказов. Загружает состав выбранного заказа в нижнюю таблицу.
        /// </summary>
        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            // Проверяем, что кликнули по строке с данными, а не по заголовку
            if (e.RowIndex >= 0)
            {
                try
                {
                    // Получаем ID выбранного чека
                    int receiptId = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells["№ Чека"].Value);

                    // Запрашиваем состав из БД и привязываем к нижней таблице
                    dgvOrderDetails.DataSource = DbManager.GetReceiptItems(receiptId);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка загрузки состава заказа: " + ex.Message);
                }
            }
        }

        private void AllOrdersForm_FormClosing(object sender, FormClosingEventArgs e)
        {

        }
    }
}
