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
    /// Форма "Главное меню Администратора". 
    /// Открывается после успешной авторизации пользователя с ролью "admin".
    /// Содержит кнопки для перехода к управлению пользователями, справочниками, 
    /// товарами и заказами.
    /// </summary>
    public partial class WelcomeAdmForm : Form
    {
        public WelcomeAdmForm()
        {
            InitializeComponent();
            timerInactivity.Interval = Properties.Settings.Default.timeout * 1000;
            timerInactivity.Start();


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
        /// Кнопка "Учет товаров". Открывает форму AccountingForm.
        /// </summary>
        private void button3_Click(object sender, EventArgs e)
        {
            AccountingForm acc = new AccountingForm();
            acc.ShowDialog();
        }

        /// <summary>
        /// Кнопка "Все заказы". Открывает форму AllOrdersForm.
        /// </summary>
        private void button5_Click(object sender, EventArgs e)
        {
            AllOrdersForm allOrders = new AllOrdersForm();
            allOrders.Show();
        }

        /// <summary>
        /// Кнопка "Справочники". Открывает форму ReferenceForm.
        /// </summary>
        private void button4_Click(object sender, EventArgs e)
        {
            ReferenceForm referenceForm = new ReferenceForm();
            referenceForm.ShowDialog();
        }

        /// <summary>
        /// Кнопка "Пользователи". Открывает форму UsersForm.
        /// </summary>
        private void button1_Click(object sender, EventArgs e)
        {
            UsersForm usersForm = new UsersForm();
            usersForm.ShowDialog();
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void WelcomeAdmForm_Load(object sender, EventArgs e)
        {
            
        }

        /// <summary>
        /// Обработка закрытия формы через крестик.
        /// Спрашивает подтверждение, чтобы предотвратить случайное закрытие программы.
        /// </summary>
        private void WelcomeAdmForm_FormClosing(object sender, FormClosingEventArgs e)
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

        private void WelcomeAdmForm_MouseMove(object sender, MouseEventArgs e)
        {
            // При движении мыши сбрасываем таймер
            timerInactivity.Stop();
            timerInactivity.Start();
        }

        private void WelcomeAdmForm_KeyDown(object sender, KeyEventArgs e)
        {
            timerInactivity.Stop();
            timerInactivity.Start();
        }
    }
}
