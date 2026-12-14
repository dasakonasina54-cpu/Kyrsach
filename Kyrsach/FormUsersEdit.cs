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
    /// Форма "Изменение сотрудника". Предназначена для редактирования данных уже существующего пользователя.
    /// Открывается из формы "Пользователи" при нажатии на кнопку "Изменить".
    /// Доступна только Администратору.
    /// </summary>
    public partial class FormUsersEdit : Form
    {
        // ID редактируемого пользователя
        private int _userId;

        /// <summary>
        /// Конструктор формы. Принимает ID пользователя, которого нужно отредактировать.
        /// </summary>
        public FormUsersEdit(int userId)
        {
            InitializeComponent();
            _userId = userId;
        }
        /// <summary>
        /// Загрузка формы. Заполнение ComboBox ролями и загрузка данных пользователя из БД.
        /// </summary>
        private void FormUsersEdit_Load(object sender, EventArgs e)
        {
            // 1. Сначала заполняем ComboBox
            cmbRole.Items.Clear();
            cmbRole.Items.AddRange(new object[] { "admin", "manager", "seller" });

            // 2. Загружаем данные пользователя
            DataTable dt = DbManager.GetUserById(_userId);
            if (dt.Rows.Count > 0)
            {
                DataRow row = dt.Rows[0];
                txtLogin.Text = row["full_name"].ToString();
                txtEmail.Text = row["email"].ToString();
                txtFullName.Text = row["phone"].ToString();
                txtPhone.Text = row["login"].ToString();
                txtPassword.Text = row["pass"].ToString();

                // 3. Устанавливаем роль (теперь список уже заполнен, и он найдет нужное значение)
                cmbRole.Text = row["role"].ToString();
            }
        }

        /// <summary>
        /// Конструктор без параметров (нужен для дизайнера Visual Studio).
        /// </summary>
        public FormUsersEdit()
        {
            InitializeComponent();
        }


        /// <summary>
        /// Кнопка "Сохранить". Проверяет введенные данные и обновляет пользователя в БД.
        /// </summary>
        private void btnSave_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. Проверка ФИО на пустоту и количество слов (Фамилия + Имя)
                if (string.IsNullOrWhiteSpace(txtLogin.Text))
                {
                    MessageBox.Show("Введите ФИО!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string[] fioParts = txtLogin.Text.Trim().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (fioParts.Length < 2)
                {
                    MessageBox.Show("Введите как минимум Фамилию и Имя!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 2. Ограничение длины Логина (4-32)
                // Внимание: txtPhone - это поле, где у вас хранится Логин
                if (txtPhone.Text.Length < 4 || txtPhone.Text.Length > 32)
                {
                    MessageBox.Show("Логин должен быть от 4 до 32 символов!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 3. Ограничение длины Пароля (8-64)
                if (txtPassword.Text.Length < 8 || txtPassword.Text.Length > 64)
                {
                    MessageBox.Show("Пароль должен быть от 8 до 64 символов!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // 4. Сохранение изменений (без проверки дубликатов, т.к. это редактирование)
                DbManager.UpdateUser(_userId, txtLogin.Text, txtEmail.Text, txtFullName.Text, txtPhone.Text, txtPassword.Text, cmbRole.Text);

                MessageBox.Show("Данные обновлены!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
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
        /// Событие изменения текста в поле ФИО (txtLogin).
        /// Делает заглавными первые буквы каждого слова (Фамилия, Имя, Отчество).
        /// </summary>
        private void txtLogin_TextChanged(object sender, EventArgs e) //фио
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

        //private void txtFullName_TextChanged(object sender, EventArgs e)
        //{
            
        //}

        private void txtPassword_TextChanged(object sender, EventArgs e)
        {

        }

        /// <summary>
        /// Валидация поля Email (txtEmail).
        /// Внимание: в текущей реализации этот метод разрешает только русские буквы и дефис,
        /// что не совсем корректно для Email (там должны быть английские буквы, @ и точка).
        /// Возможно, этот метод стоит привязать к полю ФИО, а не к Email.
        /// </summary>
        private void txtEmail_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Разрешаем только русские буквы, пробел, дефис и Backspace
            if (!(e.KeyChar >= 'А' && e.KeyChar <= 'я') && e.KeyChar != ' ' && e.KeyChar != '-' && !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void txtFullName_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsDigit(e.KeyChar) && e.KeyChar != '+' && e.KeyChar != '(' && e.KeyChar != ')'
        && e.KeyChar != '-' && e.KeyChar != ' ' && !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
            }
        }
    }
}
