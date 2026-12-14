using NetOffice.VBIDEApi;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Kyrsach
{
    /// <summary>
    /// Форма "Главное меню Товароведа".
    /// Открывается после успешной авторизации пользователя с ролью "manager".
    /// Содержит кнопки для перехода к управлению товарами и просмотру заказов.
    /// </summary>
    public partial class WelcomeMerchForm : Form
    {
        public WelcomeMerchForm()
        {
            InitializeComponent();
            // Устанавливаем интервал из настроек
            timerInactivity.Interval = Properties.Settings.Default.timeout * 1000;
            timerInactivity.Start();
        }

        /// <summary>
        /// Кнопка "Учет товаров". Открывает форму AccountingForm.
        /// </summary>
        private void button1_Click(object sender, EventArgs e)
        {
            AccountingForm acc = new AccountingForm();
            acc.ShowDialog();
        }

        /// <summary>
        /// Кнопка "Выйти из учетной записи".
        /// Показывает подтверждение, и если пользователь согласен,
        /// скрывает текущую форму и открывает форму авторизации.
        /// </summary>
        private void button2_Click(object sender, EventArgs e)
        {
            // Подтверждение выхода из учетной записи
            DialogResult result = MessageBox.Show("Вы уверены, что хотите выйти из учетной записи?",
                                                  "Подтверждение выхода",
                                                  MessageBoxButtons.YesNo,
                                                  MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                AuthForm auth = new AuthForm();
                this.Hide();           // Скрываем текущую форму
                auth.ShowDialog();     // Показываем авторизацию и ждем
                this.Close();          // Закрываем текущую форму, когда авторизация завершится
            }
        }

        /// <summary>
        /// Кнопка "Все заказы". Открывает форму AllOrdersForm.
        /// </summary>
        private void button5_Click(object sender, EventArgs e)
        {
            AllOrdersForm allOrdersForm = new AllOrdersForm();
            allOrdersForm.Show();
        }

        private void WelcomeMerchForm_Load(object sender, EventArgs e)
        {

        }

        /// <summary>
        /// Обработка закрытия формы через крестик.
        /// Спрашивает подтверждение, чтобы предотвратить случайное закрытие программы.
        /// </summary>
        private void WelcomeMerchForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Если пользователь закрывает программу через крестик
            if (e.CloseReason == CloseReason.UserClosing)
            {
                DialogResult result = MessageBox.Show("Вы уверены, что хотите выйти из программы?",
                                                      "Подтверждение выхода",
                                                      MessageBoxButtons.YesNo,
                                                      MessageBoxIcon.Question);

                // Если нажали "Нет" - отменяем закрытие
                if (result == DialogResult.No)
                {
                    e.Cancel = true;
                }
            }
        }

        private void timerInactivity_Tick(object sender, EventArgs e)
        {
            timerInactivity.Stop(); // Останавливаем таймер

            // Создаем новую форму авторизации
            AuthForm auth = new AuthForm();
            this.Hide();           // Скрываем текущую форму
            auth.ShowDialog();     // Показываем авторизацию и ждем
            this.Close();          // Закрываем текущую форму, когда авторизация завершится
        }

        private void WelcomeMerchForm_MouseMove(object sender, MouseEventArgs e)
        {
            timerInactivity.Stop();
            timerInactivity.Start();
        }

        private void WelcomeMerchForm_KeyDown(object sender, KeyEventArgs e)
        {
            timerInactivity.Stop();
            timerInactivity.Start();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            ProductViewForm viewForm = new ProductViewForm();
            viewForm.ShowDialog();
        }

        private void btnWriteOffForm_Click(object sender, EventArgs e)
        {
            WriteOffForm writeOff = new WriteOffForm();
            writeOff.ShowDialog();
        }
    }
}
