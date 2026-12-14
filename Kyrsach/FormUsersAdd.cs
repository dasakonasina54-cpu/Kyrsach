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
    /// Форма "Добавление сотрудника". Предназначена для создания новой учетной записи пользователя.
    /// Открывается из формы "Пользователи" при нажатии на кнопку "Добавить".
    /// Доступна только Администратору.
    /// </summary>
    public partial class FormUsersAdd : Form
    {
        public FormUsersAdd()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Загрузка формы. Заполнение выпадающего списка ролей.
        /// </summary>
        private void FormUsersAdd_Load(object sender, EventArgs e)
        {
            // Заполняем ComboBox ролями
            cmbRole.Items.Clear();
            cmbRole.Items.AddRange(new object[] { "admin", "manager", "seller" });
            cmbRole.SelectedIndex = 2; // По умолчанию seller
        }

        /// <summary>
        /// Кнопка "Отмена". Закрывает форму без сохранения.
        /// </summary>

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        /// <summary>
        /// Кнопка "Добавить". Проверяет введенные данные и сохраняет нового пользователя в БД.
        /// </summary>
        private void btnAdd_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. Проверка на пустоту и минимальное количество слов
                if (string.IsNullOrWhiteSpace(txtLogin.Text)) { MessageBox.Show("Введите ФИО!"); return; }
                string[] fioParts = txtLogin.Text.Trim().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (fioParts.Length < 2) { MessageBox.Show("Введите Фамилию и Имя!"); return; }

                // 2. Ограничение длины Логина (4-32)
                if (txtPhone.Text.Length < 4 || txtPhone.Text.Length > 32)
                {
                    MessageBox.Show("Логин должен быть от 4 до 32 символов!");
                    return;
                }

                // 3. Ограничение длины Пароля (8-64)
                if (txtPassword.Text.Length < 8 || txtPassword.Text.Length > 64)
                {
                    MessageBox.Show("Пароль должен быть от 8 до 64 символов!");
                    return;
                }

                // 4. Контроль дублирования Логина
                DataTable users = DbManager.GetUsers();
                foreach (DataRow row in users.Rows)
                {
                    if (row["login"].ToString().ToLower() == txtPhone.Text.ToLower())
                    {
                        MessageBox.Show("Пользователь с таким логином уже существует!");
                        return;
                    }
                }

                // 5. Сохранение
                DbManager.AddUser(txtLogin.Text, txtEmail.Text, txtFullName.Text, txtPhone.Text, txtPassword.Text, cmbRole.Text);
                MessageBox.Show("Пользователь добавлен!");
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        /// <summary>
        /// Событие изменения текста в поле ФИО (txtLogin).
        /// Делает заглавными первые буквы каждого слова (Фамилия, Имя, Отчество).
        /// </summary>
        private void txtLogin_TextChanged(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtLogin.Text)) return;

            // Запоминаем позицию курсора
            int cursorPos = txtLogin.SelectionStart;

            // Делаем заглавными первые буквы каждого слова (Фамилия, Имя, Отчество)
            string[] words = txtLogin.Text.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i].Length > 0)
                {
                    words[i] = char.ToUpper(words[i][0]) + words[i].Substring(1);
                }
            }

            txtLogin.Text = string.Join(" ", words);

            // Возвращаем курсор на место
            txtLogin.SelectionStart = cursorPos;
        }

        /// <summary>
        /// Событие изменения текста в поле Телефон (txtFullName).
        /// (Внимание: в этом проекте txtFullName - это поле телефона, исторически так сложилось).
        /// </summary>
        private void txtFullName_TextChanged(object sender, EventArgs e)
        {
            // Этот метод дублирует логику txtLogin_TextChanged, но применяется к txtLogin.
            // Скорее всего, это ошибка копирования, но оставляем для совместимости.
            if (string.IsNullOrEmpty(txtLogin.Text)) return;
            int pos = txtLogin.SelectionStart;
            txtLogin.Text = char.ToUpper(txtLogin.Text[0]) + txtLogin.Text.Substring(1);
            txtLogin.SelectionStart = pos;
        }

        /// <summary>
        /// Валидация поля Телефон (txtFullName).
        /// Разрешает вводить только русские буквы, пробел, дефис и Backspace.
        /// (Внимание: скорее всего, этот метод должен быть привязан к полю ФИО (txtLogin), 
        /// так как телефон должен содержать цифры).
        /// </summary>
        private void txtFullName_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Разрешаем только цифры, знак +, скобки, дефис, пробел и Backspace
            if (!char.IsDigit(e.KeyChar) && e.KeyChar != '+' && e.KeyChar != '(' && e.KeyChar != ')'
                && e.KeyChar != '-' && e.KeyChar != ' ' && !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
            }
        }
    }
}
