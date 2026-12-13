using KyrsachGR;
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
    /// Форма "Авторизация". Предназначена для входа пользователя в систему.
    /// Реализует проверку логина/пароля, капчу, блокировку при множественных ошибках
    /// и передачу данных о текущем пользователе в другие формы.
    /// </summary>
    public partial class AuthForm : Form
    {
        // Статические переменные для хранения данных авторизованного пользователя
        public static int CurrentUserId { get; set; }
        public static string CurrentUserName { get; set; }

        private CaptchaGenerator captchaGenerator = new CaptchaGenerator();
        private int failedAttempts = 0; // Счетчик неудачных попыток

        // Хардкод-пользователи для тестов (если БД недоступна)
        private readonly Dictionary<string, (string Password, string Role)> testUsers =
            new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            { "admin",   ("admin",   "admin")   },
            { "manager", ("manager", "manager") },
            { "seller",  ("seller",  "seller")  }
        };

        public AuthForm()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Загрузка формы. Заполнение выпадающего списка логинов из базы данных.
        /// </summary>
        private void AuthForm_Load(object sender, EventArgs e)
        {
            try
            {
                // 1. Очищаем список от старых данных (если были)
                comboBoxLogin.Items.Clear();

                // 2. Получаем массив логинов из базы данных
                string[] logins = DbManager.GetLogins();

                // 3. Заполняем выпадающий список
                comboBoxLogin.Items.Add("manager");
                comboBoxLogin.Items.Add("seller");
                comboBoxLogin.Items.AddRange(logins);

            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить список логинов: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Кнопка "Войти". Основная логика авторизации.
        /// </summary>
        private void btnLogin_Click(object sender, EventArgs e)
        {
            string login = comboBoxLogin.Text.Trim();
            string password = txtPassword.Text;

            // 1. Проверка на пустоту
            if (string.IsNullOrWhiteSpace(login))
            {
                MessageBox.Show("Введите логин!");
                return;
            }

            // 2. Проверка длины пароля
            if (password.Length < 4)
            {
                MessageBox.Show("Пароль должен содержать минимум 4 символа!", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPassword.Focus();
                return;
            }

            // 3. ПРОВЕРКА КАПЧИ (если она видима)
            if (pbCaptcha.Visible)
            {
                if (txtCaptcha.Text.Trim().ToUpper() != captchaGenerator.Text)
                {
                    MessageBox.Show("Неверный код с картинки! Попробуйте еще раз.");
                    RefreshCaptcha();
                    return;
                }
            }

            // ============================================================
            // 4. ПРОВЕРКА ВСТРОЕННОЙ УЧЕТНОЙ ЗАПИСИ ADMIN (не из БД)
            // ============================================================
            if (login == "admin" && password == "admin")
            {
                // Устанавливаем данные для текущего пользователя (заглушка для админа)
                CurrentUserId = 0;
                CurrentUserName = "Администратор Системы";

                // Открываем форму администратора
                WelcomeAdmForm admForm = new WelcomeAdmForm();
                this.Hide();
                admForm.ShowDialog();
                this.Close();
                return; // Выходим, чтобы не проверять БД дальше
            }

            // ============================================================
            // 5. ПРОВЕРКА ОСТАЛЬНЫХ ПОЛЬЗОВАТЕЛЕЙ ЧЕРЕЗ БД
            // ============================================================
            bool isLoginCorrect = false;
            bool isPasswordCorrect = false;
            string userRole = null;

            // Проверяем в хардкоде (тестовые пользователи)
            if (testUsers.ContainsKey(login))
            {
                isLoginCorrect = true;
                var testUser = testUsers[login];
                if (testUser.Password == password)
                {
                    isPasswordCorrect = true;
                    userRole = testUser.Role;
                }
            }
            else
            {
                // Проверяем в БД (метод Authenticate уже хеширует пароль внутри себя)
                try
                {
                    string dbRole = DbManager.Authenticate(login, password);
                    if (dbRole != null)
                    {
                        isLoginCorrect = true;
                        isPasswordCorrect = true;
                        userRole = dbRole;
                    }
                    else
                    {
                        // Если БД не вернула роль, проверяем, есть ли такой логин вообще (для точного сообщения)
                        string[] allLogins = DbManager.GetLogins();
                        if (Array.IndexOf(allLogins, login) >= 0) isLoginCorrect = true;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка БД: " + ex.Message);
                    return;
                }
            }

            // 6. ОБРАБОТКА РЕЗУЛЬТАТА
            if (isLoginCorrect && isPasswordCorrect)
            {
                // УСПЕХ
                failedAttempts = 0;
                OpenFormByRole(userRole);
            }
            else
            {
                // ОШИБКА
                failedAttempts++;

                // Формируем точное сообщение об ошибке
                if (!isLoginCorrect)
                    MessageBox.Show("Пользователя с таким логином не существует!", "Ошибка входа", MessageBoxButtons.OK, MessageBoxIcon.Error);
                else if (!isPasswordCorrect)
                    MessageBox.Show("Неверный пароль! Проверьте раскладку клавиатуры.", "Ошибка входа", MessageBoxButtons.OK, MessageBoxIcon.Error);

                HandleFailedLogin();
            }
        }

        private void HandleFailedLogin()
        {
            // Логика по капчи:
            // 1 попытка: просто ошибка
            // 2 попытка: капча
            // 3 попытка: блокировка 10 сек
            // 4 попытка: капча
            // 5 попытка: блокировка 40 сек
            // 6 попытка: блокировка 90 сек и т.д.

            if (failedAttempts == 2 || failedAttempts == 4)
            {
                // Включаем капчу на 2-й и 4-й раз
                ShowCaptcha(true);
                RefreshCaptcha();
            }
            else if (failedAttempts >= 3 && failedAttempts != 4)
            {
                // Блокировка на 3-й, 5-й, 6-й и т.д. раз
                int blockSeconds = 10;
                if (failedAttempts == 5) blockSeconds = 40;
                else if (failedAttempts > 5) blockSeconds = 40 * (failedAttempts - 4); // 6-й раз: 80 сек, 7-й: 120 сек...

                BlockInterface(blockSeconds);
            }
        }

        /// <summary>
        /// Блокировка интерфейса на заданное количество секунд.
        /// </summary>
        private void BlockInterface(int seconds)
        {
            MessageBox.Show($"Слишком много неудачных попыток!\nПриложение заблокировано на {seconds} секунд.",
                            "Блокировка", MessageBoxButtons.OK, MessageBoxIcon.Warning);

            // Блокируем все элементы
            comboBoxLogin.Enabled = false;
            txtPassword.Enabled = false;
            btnLogin.Enabled = false;
            btnExit.Enabled = false;
            txtCaptcha.Enabled = false;
            //btnRefreshCaptcha.Enabled = false;

            // Настраиваем таймер
            timerBlock.Interval = seconds * 1000; // Переводим секунды в миллисекунды
            timerBlock.Start();
        }

        /// <summary>
        /// Срабатывает по окончании таймера блокировки. Разблокирует интерфейс.
        /// </summary>
        private void timerBlock_Tick(object sender, EventArgs e)
        {
            timerBlock.Stop();

            // Разблокируем
            comboBoxLogin.Enabled = true;
            txtPassword.Enabled = true;
            btnLogin.Enabled = true;
            btnExit.Enabled = true;
            txtCaptcha.Enabled = true;
            //btnRefreshCaptcha.Enabled = true;

            // Скрываем капчу (по правилам она нужна только на 2-й и 4-й раз)
            ShowCaptcha(false);
            txtCaptcha.Text = "";
        }

        /// <summary>
        /// Показать/скрыть элементы капчи.
        /// </summary>
        private void ShowCaptcha(bool show)
        {
            pbCaptcha.Visible = show;
            txtCaptcha.Visible = show;
            lblCaptcha.Visible = show;
            //btnRefreshCaptcha.Visible = show;
        }

        /// <summary>
        /// Генерация новой капчи.
        /// </summary>
        private void RefreshCaptcha()
        {
            pbCaptcha.Image = captchaGenerator.Generate(pbCaptcha.Width, pbCaptcha.Height);
            txtCaptcha.Text = "";
            txtCaptcha.Focus();
        }

        private void btnRefreshCaptcha_Click(object sender, EventArgs e)
        {
            RefreshCaptcha();
        }

        /// <summary>
        /// Кнопка "Выход". Закрывает программу с подтверждением.
        /// </summary>
        private void btnExit_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("Вы уверены, что хотите выйти из программы?",
                                                  "Подтверждение выхода",
                                                  MessageBoxButtons.YesNo,
                                                  MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                Application.Exit();
            }
        }

        /// <summary>
        /// Открывает главную форму в зависимости от роли пользователя.
        /// Также сохраняет ID и ФИО пользователя в статические переменные.
        /// </summary>
        private void OpenFormByRole(string role)
        {
            // Получаем данные текущего пользователя из БД
            // (Для простоты используем логин, который только что ввели)
            DataTable userInfo = DbManager.GetUserByLogin(comboBoxLogin.Text);
            if (userInfo.Rows.Count > 0)
            {
                CurrentUserId = Convert.ToInt32(userInfo.Rows[0]["user_id"]);
                CurrentUserName = userInfo.Rows[0]["full_name"].ToString();
            }
            else
            {
                // Если это тестовый хардкод-пользователь
                CurrentUserId = 3; // Заглушка для тестов
                CurrentUserName = comboBoxLogin.Text;
            }

            // 2. Объявляем переменную ОДИН РАЗ перед switch
            Form nextForm = null;

            switch (role.ToLower())
            {
                case "admin":
                    nextForm = new WelcomeAdmForm();
                    break;
                case "manager":
                    nextForm = new WelcomeMerchForm();
                    break;
                case "seller":
                case "user":
                    nextForm = new WelcomeUserForm();
                    break;
                default:
                    MessageBox.Show($"Неизвестная роль: {role}");
                    return;
            }

            this.Hide();
            nextForm.ShowDialog();
            this.Close();
        }

        /// <summary>
        /// Обработка закрытия формы через крестик.
        /// </summary>
        private void AuthForm_FormClosing(object sender, FormClosingEventArgs e)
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

        /// <summary>
        /// Кнопка настроек (шестеренка). Открывает форму настроек подключения к БД.
        /// </summary>
        private void button1_Click(object sender, EventArgs e)
        {
            SettingForm settings = new SettingForm();
            settings.ShowDialog();

        }

        /// <summary>
        /// Показать/скрыть пароль (глазик).
        /// </summary>
        private void btnShowPassword_Click(object sender, EventArgs e)
        {
            // Если пароль скрыт звездочками, то показываем его
            if (txtPassword.PasswordChar == '*')
            {
                txtPassword.PasswordChar = '\0'; // '\0' означает, что маска отключена
                btnShowPassword.Text = "🙈"; // Меняем иконку на "обезьянку" 
            }
            // Иначе снова скрываем
            else
            {
                txtPassword.PasswordChar = '*';
                btnShowPassword.Text = "👁️"; // Возвращаем глазик
            }
        }
    }
}