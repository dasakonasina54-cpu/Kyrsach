using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Word = Microsoft.Office.Interop.Word;

namespace Kyrsach
{
    /// <summary>
    /// Форма "Экспорт в Word". Не отображается на экране (работает в фоне).
    /// Содержит методы для генерации чеков и отчетов в формате MS Word.
    /// Использует библиотеку Microsoft.Office.Interop.Word.
    /// </summary>
    public partial class WordExportForm : Form
    {
        public WordExportForm()
        {
            InitializeComponent();
        }

        // =================================================================
        // МЕТОД 1: Генерация чека из формы "Оформление заказа" (с корзиной)
        // =================================================================
        /// <summary>
        /// Генерирует чек для нового заказа (вызывается из Order_create после сохранения в БД).
        /// </summary>
        /// <param name="receiptId">ID созданного чека</param>
        /// <param name="cart">Таблица с товарами (корзина)</param>
        /// <param name="totalAmount">Итоговая сумма со скидкой</param>
        /// <param name="discountPercent">Процент скидки</param>
        /// <param name="sellerName">ФИО продавца</param>
        public void GenerateReceipt(int receiptId, DataTable cart, decimal totalAmount, decimal discountPercent, string sellerName)
        {
            try
            {
                // 1. Получаем данные заказа ТОЛЬКО для даты и клиента (продавца мы уже передали)
                DataTable dt = DbManager.GetOrders(1, 1000);
                DataRow order = null;
                foreach (DataRow row in dt.Rows) { if (Convert.ToInt32(row["№ Чека"]) == receiptId) { order = row; break; } }

                if (order == null) { MessageBox.Show("Заказ не найден в БД!"); return; }

                // Берем дату и клиента из БД
                string saleDate = order["Дата"].ToString();
                string customerName = order["Клиент"].ToString();


                string filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"Чек_{receiptId}.docx");

                // 2. Создаем документ Word
                Word.Application wordApp = new Microsoft.Office.Interop.Word.Application();
                wordApp.Visible = false;
                Word.Document doc = wordApp.Documents.Add();

                // --- ЗАГОЛОВОК ---
                Word.Paragraph pTitle = doc.Paragraphs.Add();
                pTitle.Range.Text = "ЧЕК";
                pTitle.Range.Font.Size = 20;
                pTitle.Range.Font.Bold = 1;
                pTitle.Alignment = Microsoft.Office.Interop.Word.WdParagraphAlignment.wdAlignParagraphCenter;
                pTitle.Range.InsertParagraphAfter();

                // --- ИНФО О ЗАКАЗЕ ---
                Word.Paragraph pInfo = doc.Paragraphs.Add();
                pInfo.Range.Text = $"Номер чека: {receiptId}\nДата: {saleDate}\nКлиент: {customerName}\nПродавец: {sellerName}";
                pInfo.Range.Font.Size = 12;
                pInfo.Range.InsertParagraphAfter();

                // --- ТАБЛИЦА С ТОВАРАМИ ---
                // Добавляем таблицу (строк = кол-во товаров + 1 заголовок, колонок = 4)
                Microsoft.Office.Interop.Word.Table table = doc.Tables.Add(pInfo.Range, cart.Rows.Count + 1, 4);
                table.Borders.Enable = 1;
                table.Range.ParagraphFormat.Alignment = Microsoft.Office.Interop.Word.WdParagraphAlignment.wdAlignParagraphCenter;

                // Заголовки
                table.Cell(1, 1).Range.Text = "Товар";
                table.Cell(1, 2).Range.Text = "Кол-во";
                table.Cell(1, 3).Range.Text = "Цена";
                table.Cell(1, 4).Range.Text = "Сумма";

                // Данные
                int rowIndex = 2;
                foreach (DataRow r in cart.Rows)
                {
                    table.Cell(rowIndex, 1).Range.Text = r["name"].ToString();
                    table.Cell(rowIndex, 2).Range.Text = r["quantity"].ToString();
                    table.Cell(rowIndex, 3).Range.Text = Convert.ToDecimal(r["price"]).ToString("C");
                    table.Cell(rowIndex, 4).Range.Text = Convert.ToDecimal(r["total"]).ToString("C");
                    rowIndex++;
                }

                // --- ИТОГОВАЯ СУММА И СКИДКА ---
                Word.Paragraph pTotal = doc.Paragraphs.Add();

                decimal subTotal = 0;
                foreach (DataRow r in cart.Rows) subTotal += Convert.ToDecimal(r["total"]);
                decimal discountAmount = subTotal - totalAmount;

                pTotal.Range.Text = $"\nСкидка ({discountPercent}%): {discountAmount:C}\nИтого к оплате: {totalAmount:C}";
                pTotal.Range.Font.Size = 14;
                pTotal.Range.Font.Bold = 1;
                pTotal.Range.InsertParagraphAfter();

                // --- СПАСИБО ЗА ПОКУПКУ ---
                Microsoft.Office.Interop.Word.Paragraph pThanks = doc.Paragraphs.Add();
                pThanks.Range.Text = "Спасибо за покупку!";
                pThanks.Range.Font.Size = 12;
                pThanks.Range.Font.Italic = 1;
                pThanks.Alignment = Word.WdParagraphAlignment.wdAlignParagraphCenter;

                // Сохраняем и открываем
                doc.SaveAs2(filePath);
                doc.Close();
                wordApp.Quit();

                System.Diagnostics.Process.Start(filePath);
            }
            catch (Exception ex) { MessageBox.Show("Ошибка Word: " + ex.Message); }
        }


        // =================================================================
        // МЕТОД 2: Генерация отчета о продажах (с таблицей всех заказов)
        // =================================================================
        /// <summary>
        /// Генерирует отчет о продажах за период (вызывается из AllOrdersForm).
        /// </summary>

        public void GenerateReport(DateTime dateFrom, DateTime dateTo)
        {
            // ВРЕМЕННАЯ ОТЛАДКА: Покажет, какие даты приходят из формы
            // MessageBox.Show($"Ищем с {dateFrom:dd.MM.yyyy HH:mm:ss} по {dateTo:dd.MM.yyyy HH:mm:ss}");

            try
            {
                // 1. Получаем общую информацию
                decimal totalRevenue = DbManager.GetRevenue(dateFrom, dateTo);
                int totalOrders = DbManager.GetOrdersCountByDate(dateFrom, dateTo);

                string filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"Отчет_{dateFrom:yyyyMMdd}_{dateTo:yyyyMMdd}.docx");

                // 2. Создаем документ Word
                Word.Application wordApp = new Word.Application();
                wordApp.Visible = false;
                Word.Document doc = wordApp.Documents.Add();

                // --- ЗАГОЛОВОК ---
                Word.Paragraph p1 = doc.Paragraphs.Add();
                p1.Range.Text = "ОТЧЕТ О ПРОДАЖАХ";
                p1.Range.Font.Size = 20;
                p1.Range.Font.Bold = 1;
                p1.Alignment = Word.WdParagraphAlignment.wdAlignParagraphCenter;
                p1.Range.InsertParagraphAfter();

                // --- ОБЩАЯ ИНФОРМАЦИЯ ---
                Word.Paragraph p2 = doc.Paragraphs.Add();
                p2.Range.Text = $"Период: с {dateFrom:dd.MM.yyyy} по {dateTo:dd.MM.yyyy}\nДата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}\n\nОбщая выручка за период: {totalRevenue:C}\nКоличество заказов: {totalOrders}\n\nСписок заказов:";
                p2.Range.Font.Size = 12;
                p2.Range.InsertParagraphAfter();

                // --- ПОЛУЧАЕМ ЗАКАЗЫ ---
                DataTable ordersDt = DbManager.GetOrders(1, 10000, "", "Все");

                // Фильтруем заказы по дате
                var filteredOrders = ordersDt.AsEnumerable()
                    .Where(row => {
                        DateTime saleDate = Convert.ToDateTime(row["Дата"]);
                        return saleDate.Date >= dateFrom.Date && saleDate.Date <= dateTo.Date;
                    }).ToList();

                if (filteredOrders.Count > 0)
                {
                    // 1. СНАЧАЛА СЧИТАЕМ ТОЧНОЕ КОЛИЧЕСТВО СТРОК ДЛЯ ТАБЛИЦЫ
                    int totalRows = 1; // 1 строка для шапки таблицы
                    foreach (var order in filteredOrders)
                    {
                        totalRows++; // Строка для заголовка заказа
                        int receiptId = Convert.ToInt32(order["№ Чека"]);
                        DataTable itemsCount = DbManager.GetReceiptItems(receiptId);
                        totalRows += itemsCount.Rows.Count; // Строки для каждого товара
                    }

                    // 2. СОЗДАЕМ ТАБЛИЦУ ПРАВИЛЬНОГО РАЗМЕРА
                    Word.Table table = doc.Tables.Add(p2.Range, totalRows, 2);
                    table.Borders.Enable = 1;
                    table.Range.ParagraphFormat.Alignment = Word.WdParagraphAlignment.wdAlignParagraphLeft;

                    // Заголовки таблицы
                    table.Cell(1, 1).Range.Text = "Заказ / Товар";
                    table.Cell(1, 2).Range.Text = "Сумма";
                    table.Cell(1, 1).Range.Font.Bold = 1;
                    table.Cell(1, 2).Range.Font.Bold = 1;

                    int rowIndex = 2;
                    foreach (var order in filteredOrders)
                    {
                        int receiptId = Convert.ToInt32(order["№ Чека"]);
                        string clientName = order["Клиент"].ToString();
                        decimal orderSum = Convert.ToDecimal(order["Сумма"]);
                        string orderDate = Convert.ToDateTime(order["Дата"]).ToString("dd.MM.yyyy HH:mm");

                        // --- СТРОКА ЗАКАЗА (ЖЕЛТАЯ) ---
                        Word.Range cellRange1 = table.Cell(rowIndex, 1).Range;
                        cellRange1.Text = $"Заказ №{receiptId} от {orderDate} (Клиент: {clientName})";
                        cellRange1.Font.Bold = 1;
                        cellRange1.Shading.BackgroundPatternColor = Word.WdColor.wdColorYellow; // Заливка

                        Word.Range cellRange2 = table.Cell(rowIndex, 2).Range;
                        cellRange2.Text = orderSum.ToString("C");
                        cellRange2.Font.Bold = 1;
                        cellRange2.Shading.BackgroundPatternColor = Word.WdColor.wdColorYellow; // Заливка

                        rowIndex++;

                        // --- ТОВАРЫ В ЗАКАЗЕ ---
                        DataTable items = DbManager.GetReceiptItems(receiptId);
                        foreach (DataRow item in items.Rows)
                        {
                            string itemName = item["name"].ToString();
                            int qty = Convert.ToInt32(item["quantity"]);
                            decimal price = Convert.ToDecimal(item["price_per_unit"]);
                            decimal itemTotal = qty * price;

                            Word.Range itemCell = table.Cell(rowIndex, 1).Range;
                            itemCell.Text = $"    - {itemName} ({qty} шт.)";
                            itemCell.Font.Italic = 1;

                            table.Cell(rowIndex, 2).Range.Text = itemTotal.ToString("C");
                            rowIndex++;
                        }
                    }
                }

                // Сохраняем и открываем
                doc.SaveAs(filePath);
                doc.Close();
                wordApp.Quit();

                System.Diagnostics.Process.Start(filePath);
            }
            catch (Exception ex) { MessageBox.Show("Ошибка Word: " + ex.Message); }
        }


        private void WordExportForm_Load(object sender, EventArgs e)
        {

        }

        // =================================================================
        // МЕТОД 3: Генерация чека из формы "Все заказы" (без корзины, данные из БД)
        // =================================================================
        /// <summary>
        /// Генерирует чек для выбранного заказа (вызывается из AllOrdersForm).
        /// Данные о товарах берутся напрямую из БД.
        /// </summary>
        public void GenerateReceiptFromDb(int receiptId)
        {
            try
            {
                // Получаем данные заказа (ФИО продавца, дата и т.д.)
                DataTable dt = DbManager.GetOrders(1, 1000);
                DataRow order = null;
                foreach (DataRow row in dt.Rows) { if (Convert.ToInt32(row["№ Чека"]) == receiptId) { order = row; break; } }
                if (order == null) { MessageBox.Show("Заказ не найден в БД!"); return; }

                // Получаем состав заказа из БД
                DataTable cart = DbManager.GetReceiptItems(receiptId);

                string sellerName = order["Продавец"].ToString();
                string saleDate = order["Дата"].ToString();
                string customerName = order["Клиент"].ToString();
                decimal totalAmount = Convert.ToDecimal(order["Сумма"]);

                string filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"Чек_{receiptId}.docx");

                Word.Application wordApp = new Word.Application();
                wordApp.Visible = false;
                Word.Document doc = wordApp.Documents.Add();

                // Заголовок
                Word.Paragraph pTitle = doc.Paragraphs.Add();
                pTitle.Range.Text = "ЧЕК";
                pTitle.Range.Font.Size = 20;
                pTitle.Range.Font.Bold = 1;
                pTitle.Alignment = Word.WdParagraphAlignment.wdAlignParagraphCenter;
                pTitle.Range.InsertParagraphAfter();

                // Инфо
                Word.Paragraph pInfo = doc.Paragraphs.Add();
                pInfo.Range.Text = $"Номер чека: {receiptId}\nДата: {saleDate}\nКлиент: {customerName}\nПродавец: {sellerName}";
                pInfo.Range.Font.Size = 12;
                pInfo.Range.InsertParagraphAfter();

                // Таблица
                Word.Table table = doc.Tables.Add(pInfo.Range, cart.Rows.Count + 1, 4);
                table.Borders.Enable = 1;
                table.Range.ParagraphFormat.Alignment = Word.WdParagraphAlignment.wdAlignParagraphCenter;

                table.Cell(1, 1).Range.Text = "Товар";
                table.Cell(1, 2).Range.Text = "Кол-во";
                table.Cell(1, 3).Range.Text = "Цена";
                table.Cell(1, 4).Range.Text = "Сумма";

                int rowIndex = 2;
                foreach (DataRow r in cart.Rows)
                {
                    // ИСПРАВЛЕНО: используем name, quantity, price_per_unit
                    table.Cell(rowIndex, 1).Range.Text = r["name"].ToString();
                    table.Cell(rowIndex, 2).Range.Text = r["quantity"].ToString();
                    table.Cell(rowIndex, 3).Range.Text = Convert.ToDecimal(r["price_per_unit"]).ToString("C");
                    table.Cell(rowIndex, 4).Range.Text = (Convert.ToDecimal(r["price_per_unit"]) * Convert.ToInt32(r["quantity"])).ToString("C");
                    rowIndex++;
                }

                // Итог
                Word.Paragraph pTotal = doc.Paragraphs.Add();
                pTotal.Range.Text = $"\nИтого к оплате: {totalAmount:C}";
                pTotal.Range.Font.Size = 14;
                pTotal.Range.Font.Bold = 1;
                pTotal.Range.InsertParagraphAfter();

                Word.Paragraph pThanks = doc.Paragraphs.Add();
                pThanks.Range.Text = "Спасибо за покупку!";
                pThanks.Range.Font.Size = 12;
                pThanks.Range.Font.Italic = 1;
                pThanks.Alignment = Word.WdParagraphAlignment.wdAlignParagraphCenter;


                doc.SaveAs(filePath);
                doc.Close();
                wordApp.Quit();

                System.Diagnostics.Process.Start(filePath);
            }
            catch (Exception ex) { MessageBox.Show("Ошибка Word: " + ex.Message); }
        }

        // Генерация акта о списании товаров
        public void GenerateWriteOffAct(int productId, int qty, string reason, decimal totalCost)
        {
            try
            {
                // Получаем данные товара
                DataTable dt = DbManager.GetProductById(productId);
                string productName = dt.Rows[0]["name"].ToString();

                string filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"Акт_списания_{DateTime.Now:yyyyMMdd}.docx");

                Word.Application wordApp = new Word.Application();
                wordApp.Visible = false;
                Word.Document doc = wordApp.Documents.Add();

                // Заголовок
                Word.Paragraph pTitle = doc.Paragraphs.Add();
                pTitle.Range.Text = "АКТ О СПИСАНИИ ТОВАРОВ";
                pTitle.Range.Font.Size = 20;
                pTitle.Range.Font.Bold = 1;
                pTitle.Alignment = Word.WdParagraphAlignment.wdAlignParagraphCenter;
                pTitle.Range.InsertParagraphAfter();

                // Инфо
                Word.Paragraph pInfo = doc.Paragraphs.Add();
                pInfo.Range.Text = $"Дата: {DateTime.Now:dd.MM.yyyy}\nСотрудник: {AuthForm.CurrentUserName}\n\nСписан товар: {productName}\nКоличество: {qty} шт.\nПричина: {reason}\nОбщая сумма списания: {totalCost:C}";
                pInfo.Range.Font.Size = 14;
                pInfo.Range.InsertParagraphAfter();

                // Подпись
                Word.Paragraph pSign = doc.Paragraphs.Add();
                pSign.Range.Text = "\n\nПодпись ответственного лица: ____________________";
                pSign.Range.Font.Size = 12;
                pSign.Alignment = Word.WdParagraphAlignment.wdAlignParagraphRight;

                doc.SaveAs2(filePath);
                doc.Close();
                wordApp.Quit();

                System.Diagnostics.Process.Start(filePath);
            }
            catch (Exception ex) { MessageBox.Show("Ошибка Word: " + ex.Message); }
        }
    }
}
