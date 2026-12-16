using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace RentalBikes
{
    internal class Program
    {
        // Місткість сховища: стільки записів можна зберегти, це число не змінюється
        const int Capacity = 100;

        // Роздільник полів у CSV: українські Excel і LibreOffice очікують «;» (кома в них — десятковий знак).
        // Один раз у константі, щоб не розкидати літерал по коду
        const string Separator = ";";

        // Місткість довідника моделей велосипедів: двадцяти позицій вистачить із запасом
        const int CatCapacity = 20;

        // Місткість сховища користувачів
        const int UserCapacity = 20;

        // Дві ролі застосунку; роль при реєстрації завжди звичайна, адміністратора створює лише програма
        const string UserRole = "користувач";
        const string AdminRole = "адміністратор";

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8; // щоб кирилиця й емодзі правильно читалися з клавіатури

            ShowDataPaths();

            // Масиви сутності «Видача»: по одному на кожне поле, довжина однакова
            int[] ids = new int[Capacity];
            int[] modelCodes = new int[Capacity];
            string[] clients = new string[Capacity];
            DateTime[] issuedAt = new DateTime[Capacity];
            int[] hours = new int[Capacity];
            double[] tariffs = new double[Capacity];
            double[] deposits = new double[Capacity];
            bool[] returned = new bool[Capacity];

            // Масиви довідника «Модель велосипеда»: код, назва, чи активна позиція
            int[] catIds = new int[CatCapacity];
            string[] catNames = new string[CatCapacity];
            bool[] catActive = new bool[CatCapacity];

            // catCount — скільки позицій у довіднику, nextCatId — який код отримає наступна
            int catCount = 0;
            int nextCatId = 1;

            // Масиви сутності «Користувач»: код, логін, відбиток пароля (самого пароля ніде немає), прізвище та ім'я, роль, чи активний
            int[] userIds = new int[UserCapacity];
            string[] logins = new string[UserCapacity];
            int[] hashes = new int[UserCapacity];
            string[] fullNames = new string[UserCapacity];
            string[] roles = new string[UserCapacity];
            bool[] userActive = new bool[UserCapacity];

            int userCount = 0;
            int nextUserId = 1;

            // count — скільки комірок зайнято, nextId — який номер отримає наступний запис
            int count = 0;
            int nextId = 1;

            // Ознака «є незбережені зміни»: її ставлять усі методи, що правлять дані, а скидає збереження чи завантаження
            bool unsaved = false;

            // Автоматичне завантаження при запуску: якщо файлу ще немає, програма про це скаже й почне з порожнього сховища
            LoadAll(ids, modelCodes, clients, issuedAt,
                hours, tariffs, deposits, returned, ref count, ref nextId,
                catIds, catNames, catActive, ref catCount, ref nextCatId,
                userIds, logins, hashes, fullNames, roles, userActive, ref userCount, ref nextUserId);

            // Якщо сховище користувачів порожнє, програма сама створює першого адміністратора
            EnsureFirstAdmin(userIds, logins, hashes, fullNames, roles, userActive, ref userCount, ref nextUserId);

            bool appRunning = true;

            while (appRunning)
            {
                // До входу жодна дія меню не доступна: спершу вхід або реєстрація
                int current = AuthMenu(userIds, logins, hashes, fullNames, roles, userActive, ref userCount, ref nextUserId, ref unsaved);

                if (current == -1)
                {
                    SaveOnExit(ref unsaved,
                        ids, modelCodes, clients, issuedAt,
                        hours, tariffs, deposits, returned, count,
                        catIds, catNames, catActive, catCount,
                        userIds, logins, hashes, fullNames, roles, userActive, userCount);
                    break; // користувач обрав «вихід» на екрані входу
                }

                string role = roles[current]; // роль того, хто увійшов; її отримують методи, що вимагають прав

                bool loggedIn = true;

                while (loggedIn)
                {
                    ShowMenu(fullNames[current], roles[current]);
                    string choice = Console.ReadLine();
                    Console.WriteLine();

                    switch (choice)
                    {
                        case "1":
                            ShowIssues(ids, modelCodes, clients, issuedAt,
                                hours, tariffs, deposits, returned,
                                catIds, catNames, catCount,
                                count);
                            ShowSummary(modelCodes, hours, tariffs, count, catIds, catNames, catCount);
                            Pause();
                            break;
                        case "2":
                            AddIssue(role, ids, modelCodes, clients, issuedAt,
                                hours, tariffs, deposits, returned,
                                catIds, catNames, catActive, catCount,
                                ref count, ref nextId, ref unsaved);
                            Pause();
                            break;
                        case "3":
                            SearchIssues(ids, modelCodes, clients, issuedAt,
                                hours, tariffs, deposits, returned,
                                catIds, catNames, catCount,
                                count);
                            Pause();
                            break;
                        case "4":
                            ChangeIssue(role, ids, modelCodes, clients, issuedAt,
                                hours, tariffs, deposits, returned,
                                catIds, catNames, catActive, catCount,
                                count, ref unsaved);
                            Pause();
                            break;
                        case "5":
                            DeleteIssue(role, ids, modelCodes, clients, issuedAt,
                                hours, tariffs, deposits, returned,
                                ref count, ref unsaved);
                            Pause();
                            break;
                        case "6":
                            ShowPivot(modelCodes, issuedAt, hours, count, catIds, catNames, catCount);
                            Pause();
                            break;
                        case "7":
                            if (RequireAdmin(role))
                            {
                                if (SaveAll(ids, modelCodes, clients, issuedAt,
                                        hours, tariffs, deposits, returned, count,
                                        catIds, catNames, catActive, catCount,
                                        userIds, logins, hashes, fullNames, roles, userActive, userCount))
                                {
                                    unsaved = false;
                                }
                            }

                            Pause();
                            break;
                        case "8":
                            if (RequireAdmin(role))
                            {
                                if (unsaved && !ReadBool("Незбережені зміни буде втрачено. Завантажити з файлів? (так/ні): "))
                                {
                                    Console.WriteLine("Скасовано.");
                                }
                                else
                                {
                                    string myLogin = logins[current]; // масиви користувачів можуть змінитися, тож запам'ятовуємо логін

                                    LoadAll(ids, modelCodes, clients, issuedAt,
                                    hours, tariffs, deposits, returned, ref count, ref nextId,
                                    catIds, catNames, catActive, ref catCount, ref nextCatId,
                                    userIds, logins, hashes, fullNames, roles, userActive, ref userCount, ref nextUserId);
                                    EnsureFirstAdmin(userIds, logins, hashes, fullNames, roles, userActive, ref userCount, ref nextUserId);
                                    unsaved = false;

                                    current = FindLogin(logins, userCount, myLogin);

                                    if (current == -1)
                                    {
                                        Console.WriteLine("Вашого облікового запису немає в завантажених даних. Увійдіть знову.");
                                        loggedIn = false;
                                    }
                                    else
                                    {
                                        role = roles[current]; // роль у файлі могла змінитися
                                    }
                                }
                            }

                            Pause();
                            break;
                        case "9":
                            CsvMenu(role, ids, modelCodes, clients, issuedAt,
                                hours, tariffs, deposits, returned,
                                catIds, catNames, catCount,
                                ref count, ref nextId, ref unsaved);

                            Pause();
                            break;
                        case "10":
                            if (RequireAdmin(role))
                            {
                                if (catCount == 0)
                                {
                                    FillTestCategories(role, catIds, catNames, catActive, ref catCount, ref nextCatId, ref unsaved);
                                }

                                FillTestData(role, ids, modelCodes, clients, issuedAt,
                                    hours, tariffs, deposits, returned,
                                    ref count, ref nextId, ref unsaved);
                            }

                            Pause();
                            break;
                        case "11":
                            ShowTotals(ids, modelCodes, hours, tariffs, count, catIds, catNames, catCount);
                            Pause();
                            break;
                        case "12":
                            ManageCategories(role, catIds, catNames, catActive, ref catCount, ref nextCatId, ref unsaved);
                            Pause();
                            break;
                        case "13":
                            ExploreText();
                            Pause();
                            break;
                        case "14":
                            ChangePassword(hashes, current, ref unsaved);
                            Pause();
                            break;
                        case "15":
                            Console.WriteLine("Ви вийшли з облікового запису.");
                            loggedIn = false; // повертаємося на екран входу
                            Pause();
                            break;
                        case "0":
                            SaveOnExit(ref unsaved,
                        ids, modelCodes, clients, issuedAt,
                        hours, tariffs, deposits, returned, count,
                        catIds, catNames, catActive, catCount,
                        userIds, logins, hashes, fullNames, roles, userActive, userCount);
                            loggedIn = false;
                            appRunning = false;
                            break;
                        default: ShowUnknownChoice(); Pause(); break;
                    }
                }
            }

            Console.WriteLine("До побачення.");
        }

        // Виводить головне меню за роллю: звичайний користувач бачить перегляд, пошук і звіти, адміністратор — усе.
        // Але сховати пункт — не те саме, що заборонити дію: самі методи теж перевіряють роль (RequireAdmin)
        static void ShowMenu(string fullName, string role)
        {
            bool admin = IsAdmin(role);

            Console.WriteLine("=== Прокат велосипедів ===");
            Console.WriteLine($"Увійшли: {fullName} ({role})");
            Console.WriteLine("1 — показати всі записи");

            if (admin)
            {
                Console.WriteLine("2 — додати запис");
            }

            Console.WriteLine("3 — знайти за умовою");

            if (admin)
            {
                Console.WriteLine("4 — змінити запис");
                Console.WriteLine("5 — видалити запис");
            }

            Console.WriteLine("6 — зведена таблиця");

            if (admin)
            {
                Console.WriteLine("7 — зберегти у файл");
                Console.WriteLine("8 — завантажити з файлу");
                Console.WriteLine("9 — експорт та імпорт CSV");
                Console.WriteLine("10 — заповнити тестовими записами");
            }

            Console.WriteLine("11 — підсумки");

            if (admin)
            {
                Console.WriteLine("12 — довідник моделей велосипедів");
            }

            Console.WriteLine("13 — дослідження кодів символів");
            Console.WriteLine("14 — змінити пароль");
            Console.WriteLine("15 — вийти з облікового запису");
            Console.WriteLine("0 — вихід");
            Console.Write("Ваш вибір: ");
        }

        // Чекає натискання клавіші й очищає екран
        static void Pause()
        {
            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true);
            Console.Clear();
        }

        // Повідомляє, що такого пункту меню немає
        static void ShowUnknownChoice()
        {
            Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
        }

        // Повідомляє, що пункт меню ще не реалізовано
        static void ShowNotReady()
        {
            Console.WriteLine("Поки не зроблено.");
        }

        // Питає ціле число в межах [min; max] і повторює запит, доки не отримає прийнятне
        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Console.ReadLine();
                int value;

                if (!int.TryParse(text, out value))
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                }
                else if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                }
                else
                {
                    return value;
                }
            }
        }

        // Питає дійсне число в межах [min; max] і повторює запит, доки не отримає прийнятне
        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Console.ReadLine() ?? "";
                text = text.Trim().Replace(',', '.');
                double value;

                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                    || double.IsNaN(value))
                {
                    Console.WriteLine("Помилка: введіть число, наприклад 2,5.");
                }
                else if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                }
                else
                {
                    return value;
                }
            }
        }

        // Питає рядок довжиною від minLength до maxLength символів; введене нормалізується (див. Normalize)
        static string ReadText(string prompt, int minLength, int maxLength)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Normalize(Console.ReadLine());

                if (text.Length >= minLength && text.Length <= maxLength)
                {
                    return text;
                }

                Console.WriteLine($"Помилка: потрібно від {minLength} до {maxLength} символів.");
            }
        }

        // Підганяє значення до ширини width: коротке доповнює пробілами, довге обрізає й ставить «…».
        // Три крапки одним символом займають одну позицію, тому беремо width - 1 символів
        static string Fit(string value, int width)
        {
            if (value.Length <= width)
            {
                return value.PadRight(width);
            }

            return value.Substring(0, width - 1) + "…"; // Substring безпечний: довжина більша за width
        }

        // Приводить введення до ладу: обрізає пробіли по краях і стискає подвійні пробіли всередині.
        // Рядок у C# незмінний, тому метод повертає НОВИЙ рядок; null (кінець введення) вважаємо порожнім рядком
        static string Normalize(string input)
        {
            if (input == null)
            {
                return "";
            }

            string result = input.Trim().Replace('\t', ' ');

            // Одного Replace мало: «а    б» (4 пробіли) за прохід стає «а  б» (2 пробіли), тому цикл
            while (result.Contains("  "))
            {
                result = result.Replace("  ", " ");
            }

            return result;
        }

        // Перевіряє текст за змістом: літери, пробіли, дефіси й апострофи (за потреби ще цифри),
        // щонайменше дві літери. Службові символи й решта відхиляються
        static bool LooksLikeName(string value, bool allowDigits)
        {
            int letters = 0;

            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i]; // value[i] — це char, тому порівнюємо з одинарними лапками

                if (char.IsLetter(c))
                {
                    letters++;
                }
                else if (c == ' ' || c == '-' || c == '\'' || c == '\u2019' || c == '\u02BC')
                {
                    // дозволені: пробіл, дефіс, апостроф (прямий і типографські) — «Петренко-Коваль», «Пилип'юк»
                }
                else if (allowDigits && char.IsDigit(c))
                {
                    // цифри дозволені лише там, де це назва (наприклад, «BMX 20»)
                }
                else
                {
                    return false;
                }
            }

            return letters >= 2;
        }

        // Питає прізвище або назву: нормалізує, перевіряє довжину, потім зміст. Повторює запит до успіху
        static string ReadName(string prompt, int minLength, int maxLength, bool allowDigits)
        {
            while (true)
            {
                Console.Write(prompt);
                string value = Normalize(Console.ReadLine());

                if (value.Length < minLength || value.Length > maxLength)
                {
                    Console.WriteLine($"Помилка: потрібно від {minLength} до {maxLength} символів.");
                }
                else if (!LooksLikeName(value, allowDigits))
                {
                    Console.WriteLine(allowDigits
                        ? "Помилка: допустимі літери, цифри, пробіли, дефіси й апострофи, щонайменше дві літери."
                        : "Помилка: допустимі лише літери, пробіли, дефіси й апострофи, щонайменше дві літери.");
                }
                else
                {
                    return value;
                }
            }
        }

        // Питає «так» або «ні» (у будь-якому регістрі) й повертає true для «так»
        static bool ReadBool(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim().ToLower();

                if (text == "так")
                {
                    return true;
                }
                if (text == "ні")
                {
                    return false;
                }

                Console.WriteLine("Помилка: введіть «так» або «ні».");
            }
        }

        // Питає дату й час у форматі дд.мм.рррр гг:хх; майбутнє й надто давні дати відхиляє
        static DateTime ReadDateTime(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim();
                DateTime value;

                if (!DateTime.TryParseExact(text, "dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
                {
                    Console.WriteLine("Помилка: введіть дату й час у форматі дд.мм.рррр гг:хх, наприклад 15.11.2026 14:30.");
                }
                else if (value > DateTime.Now)
                {
                    Console.WriteLine("Помилка: дата видачі не може бути в майбутньому.");
                }
                else if (value.Year < 2000)
                {
                    Console.WriteLine("Помилка: дата надто давня.");
                }
                else
                {
                    return value;
                }
            }
        }

        // Додає запис: спершу збирає всі поля в локальні змінні й лише потім пише в масиви.
        // Лічильники count і nextId змінюються назовні, тому передаються через ref
        static void AddIssue(string role, int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            int[] catIds, string[] catNames, bool[] catActive, int catCount,
            ref int count, ref int nextId, ref bool unsaved)
        {
            if (!RequireAdmin(role))
            {
                return;
            }

            if (count == Capacity)
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }

            if (!HasActiveCategory(catActive, catCount))
            {
                Console.WriteLine("Немає активних моделей. Спершу додайте модель у довіднику (пункт 12).");
                return;
            }

            string client = ReadName("Клієнт (2–30 символів): ", 2, 30, false);
            int modelCode = ReadCategoryCode("Номер моделі", catIds, catNames, catActive, catCount, 0);
            DateTime issued = ReadDateTime("Дата й час видачі (дд.мм.рррр гг:хх): ");
            int rentHours = ReadInt("Кількість годин (1–72): ", 1, 72);
            double tariff = ReadDouble("Тариф за годину, грн (1–1000): ", 1, 1000);
            double deposit = ReadDouble("Застава, грн (0–10000): ", 0, 10000);
            bool isReturned = ReadBool("Чи повернено (так/ні): ");

            ids[count] = nextId;
            modelCodes[count] = modelCode;
            clients[count] = client;
            issuedAt[count] = issued;
            hours[count] = rentHours;
            tariffs[count] = tariff;
            deposits[count] = deposit;
            returned[count] = isReturned;

            count++;
            nextId++;

            Console.WriteLine($"Додано запис №{ids[count - 1]}.");
            unsaved = true;
        }

        // Виводить усі записи таблицею з вирівняними стовпцями; нічого не питає
        static void ShowIssues(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            int[] catIds, string[] catNames, int catCount,
            int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            PrintIssueHeader();

            // Перебираємо до count, а не до ids.Length — інакше в таблиці будуть порожні рядки
            for (int i = 0; i < count; i++)
            {
                PrintIssueRow(i, CategoryName(modelCodes[i], catIds, catNames, catCount),
                    ids, clients, issuedAt, hours, tariffs, deposits, returned);
            }

            Console.WriteLine($"\nЗаписів: {count}.");
        }

        // Заповнює сховище дванадцятьма готовими записами без запитів; зупиняється, якщо місця немає
        static void FillTestData(string role, int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            ref int count, ref int nextId, ref bool unsaved)
        {
            if (!RequireAdmin(role))
            {
                return;
            }

            string[] testClients = { "Коваленко Олена", "Шевченко Андрій", "Бондаренко Ірина", "Мельник Дмитро", "Ткачук Марія", "Петренко Сергій",
                "Гончар Ігор", "Савченко Оксана", "Лисенко Павло", "Мороз Наталя", "Кравець Юрій", "Олійник Катерина" };
            int[] testModels = { 1, 2, 1, 4, 3, 2, 5, 3, 1, 2, 4, 1 };
            DateTime[] testDates =
            {
                new DateTime(2026, 11, 2, 10, 30, 0),
                new DateTime(2026, 11, 5, 9, 0, 0),
                new DateTime(2026, 11, 9, 15, 15, 0),
                new DateTime(2026, 11, 12, 12, 0, 0),
                new DateTime(2026, 11, 16, 17, 45, 0),
                new DateTime(2026, 11, 20, 11, 20, 0),
                new DateTime(2026, 6, 14, 11, 0, 0),
                new DateTime(2026, 7, 3, 16, 30, 0),
                new DateTime(2026, 8, 21, 10, 10, 0),
                new DateTime(2026, 9, 12, 13, 40, 0),
                new DateTime(2026, 10, 5, 9, 30, 0),
                new DateTime(2026, 10, 27, 18, 0, 0)
            };
            int[] testHours = { 2, 3, 1, 5, 4, 2, 6, 3, 8, 2, 4, 1 };
            double[] testTariffs = { 30, 45, 30, 90, 60, 45, 25, 60, 30, 45, 90, 30 };
            double[] testDeposits = { 200, 300, 200, 500, 400, 300, 150, 400, 200, 300, 500, 200 };
            bool[] testReturned = { true, true, false, true, false, true, true, true, true, true, false, true };

            int added = 0;
            for (int i = 0; i < testClients.Length; i++)
            {
                if (count == Capacity)
                {
                    Console.WriteLine("Сховище заповнене, решту записів не додано.");
                    break;
                }

                ids[count] = nextId;
                modelCodes[count] = testModels[i];
                clients[count] = testClients[i];
                issuedAt[count] = testDates[i];
                hours[count] = testHours[i];
                tariffs[count] = testTariffs[i];
                deposits[count] = testDeposits[i];
                returned[count] = testReturned[i];

                count++;
                nextId++;
                added++;
            }

            Console.WriteLine($"Додано тестових записів: {added}.");

            if (added > 0)
            {
                unsaved = true;
            }
        }

        // Повертає вартість прокату: кількість годин, помножена на тариф
        static double CalculateCost(double hours, double tariff)
        {
            return hours * tariff;
        }

        // Повертає загальний виторг: суму вартості всіх видач. Нічого не виводить; для порожнього сховища — 0
        static double CalculateRevenue(int[] hours, double[] tariffs, int count)
        {
            double total = 0; // накопичувач оголошено до циклу

            for (int i = 0; i < count; i++)
            {
                total += CalculateCost(hours[i], tariffs[i]);
            }

            return total;
        }

        // Повертає, скільки разів брали модель із кодом modelCode. Нічого не виводить
        static int CountByModel(int[] modelCodes, int count, int modelCode)
        {
            int result = 0;

            for (int i = 0; i < count; i++)
            {
                if (modelCodes[i] == modelCode)
                {
                    result++;
                }
            }

            return result;
        }

        // Виводить підсумок під таблицею: виторг і кількість видач кожної моделі
        static void ShowSummary(int[] modelCodes, int[] hours, double[] tariffs, int count,
            int[] catIds, string[] catNames, int catCount)
        {
            if (count == 0)
            {
                return; // порожнє сховище вже пояснив метод виведення таблиці
            }

            Console.WriteLine($"Загальний виторг: {CalculateRevenue(hours, tariffs, count):F2} грн.");
            Console.WriteLine("Скільки разів брали кожну модель:");

            for (int i = 0; i < catCount; i++)
            {
                Console.WriteLine($"  {catNames[i]}: {CountByModel(modelCodes, count, catIds[i])}");
            }
        }

        // Виводить шапку таблиці записів; withMatch додає стовпець «Збіг у» для пошуку за кількома полями
        static void PrintIssueHeader(bool withMatch = false)
        {
            Console.WriteLine($"{"№",4}  {"Клієнт",-20}{"Модель",-18}{"Видано",-17}{"Годин",6}{"Тариф",9}{"Застава",9}{"Повернено",11}{(withMatch ? "  Збіг у" : "")}");
        }

        // Виводить один рядок таблиці: запис із індексом index; замість коду моделі — її назва modelName;
        // match — де саме знайдено збіг (лише для пошуку за кількома полями)
        static void PrintIssueRow(int index, string modelName, int[] ids, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned, string match = "")
        {
            string stamp = issuedAt[index].ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
            string mark = returned[index] ? "так" : "ні";
            Console.WriteLine($"{ids[index],4}  {Fit(clients[index], 19)} {Fit(modelName, 17)} {stamp,-17}{hours[index],6}{tariffs[index],9:F2}{deposits[index],9:F2}{mark,11}{(match.Length > 0 ? "  " + match : "")}");
        }

        // Пошук: питає вид пошуку й викликає відповідний метод
        static void SearchIssues(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            int[] catIds, string[] catNames, int catCount,
            int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            Console.WriteLine("1 — за частиною імені клієнта");
            Console.WriteLine("2 — за діапазоном застави");
            Console.WriteLine("3 — за текстом у кількох полях");
            int kind = ReadInt("Вид пошуку (1–3): ", 1, 3);
            Console.WriteLine();

            if (kind == 1)
            {
                SearchByClient(ids, modelCodes, clients, issuedAt, hours, tariffs, deposits, returned,
                    catIds, catNames, catCount, count);
            }
            else if (kind == 2)
            {
                SearchByDeposit(ids, modelCodes, clients, issuedAt, hours, tariffs, deposits, returned,
                    catIds, catNames, catCount, count);
            }
            else
            {
                SearchByText(ids, modelCodes, clients, issuedAt, hours, tariffs, deposits, returned,
                    catIds, catNames, catCount, count);
            }
        }

        // Повертає true, якщо query міститься в value (fromStart = false) або value починається з query
        // (fromStart = true). Регістр не враховується; жоден з рядків не перетворюється на новий
        static bool TextMatches(string value, string query, bool fromStart)
        {
            if (fromStart)
            {
                return value.StartsWith(query, StringComparison.OrdinalIgnoreCase);
            }

            return value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Пошук одразу за кількома текстовими полями (клієнт і назва моделі): один запит, у кожного результату
        // зазначено, де саме збіг. Режим: будь-де в рядку або лише з початку значення
        static void SearchByText(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            int[] catIds, string[] catNames, int catCount,
            int count)
        {
            string query = ReadText("Що шукати (клієнт або модель): ", 1, 30);

            Console.WriteLine("1 — будь-де в рядку");
            Console.WriteLine("2 — лише з початку значення");
            bool fromStart = ReadInt("Режим (1–2): ", 1, 2) == 2;
            Console.WriteLine();

            int found = 0;

            for (int i = 0; i < count; i++)
            {
                string modelName = CategoryName(modelCodes[i], catIds, catNames, catCount);
                bool inClient = TextMatches(clients[i], query, fromStart);
                bool inModel = TextMatches(modelName, query, fromStart);

                if (inClient || inModel)
                {
                    if (found == 0)
                    {
                        PrintIssueHeader(true);
                    }

                    string where = inClient && inModel ? "клієнт, модель" : (inClient ? "клієнт" : "модель");
                    PrintIssueRow(i, modelName, ids, clients, issuedAt, hours, tariffs, deposits, returned, where);
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine($"За запитом «{query}» нічого не знайдено.");
            }
            else
            {
                Console.WriteLine($"\nЗнайдено записів: {found}.");
            }
        }

        // Показує всі записи, де ім'я клієнта містить введений фрагмент (регістр і зайві пробіли не мають значення)
        static void SearchByClient(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            int[] catIds, string[] catNames, int catCount,
            int count)
        {
            string query = ReadText("Частина імені клієнта: ", 1, 30);
            int found = 0;

            for (int i = 0; i < count; i++)
            {
                if (TextMatches(clients[i], query, false))
                {
                    if (found == 0)
                    {
                        PrintIssueHeader();
                    }

                    PrintIssueRow(i, CategoryName(modelCodes[i], catIds, catNames, catCount),
                    ids, clients, issuedAt, hours, tariffs, deposits, returned);
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine("Нічого не знайдено.");
            }
            else
            {
                Console.WriteLine($"\nЗнайдено записів: {found}.");
            }
        }

        // Показує всі записи із заставою від lower до upper; верхня межа не може бути меншою за нижню
        static void SearchByDeposit(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            int[] catIds, string[] catNames, int catCount,
            int count)
        {
            double lower = ReadDouble("Застава від, грн (0–10000): ", 0, 10000);
            double upper = ReadDouble($"Застава до, грн ({lower}–10000): ", lower, 10000);
            int found = 0;

            for (int i = 0; i < count; i++)
            {
                if (deposits[i] >= lower && deposits[i] <= upper)
                {
                    if (found == 0)
                    {
                        PrintIssueHeader();
                    }

                    PrintIssueRow(i, CategoryName(modelCodes[i], catIds, catNames, catCount),
                    ids, clients, issuedAt, hours, tariffs, deposits, returned);
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine("Нічого не знайдено.");
            }
            else
            {
                Console.WriteLine($"\nЗнайдено записів: {found}.");
            }
        }

        // Лінійний пошук: повертає індекс запису з номером id або -1, якщо такого немає
        static int FindIndexById(int[] ids, int count, int id)
        {
            for (int i = 0; i < count; i++)
            {
                if (ids[i] == id)
                {
                    return i; // знайшли — виходимо одразу
                }
            }

            return -1; // дійшли до кінця, нічого немає
        }

        // Питає прізвище; порожній Enter лишає поточне значення. Введене нормалізується й перевіряється за змістом
        static string ReadNameOrKeep(string prompt, string current, int minLength, int maxLength)
        {
            while (true)
            {
                Console.Write($"{prompt} [{current}]: ");
                string text = Normalize(Console.ReadLine());

                if (text.Length == 0)
                {
                    return current;
                }
                if (text.Length < minLength || text.Length > maxLength)
                {
                    Console.WriteLine($"Помилка: потрібно від {minLength} до {maxLength} символів.");
                }
                else if (!LooksLikeName(text, false))
                {
                    Console.WriteLine("Помилка: допустимі лише літери, пробіли, дефіси й апострофи, щонайменше дві літери.");
                }
                else
                {
                    return text;
                }
            }
        }

        // Питає ціле число; порожній Enter лишає поточне значення
        static int ReadIntOrKeep(string prompt, int current, int min, int max)
        {
            while (true)
            {
                Console.Write($"{prompt} [{current}]: ");
                string text = (Console.ReadLine() ?? "").Trim();
                int value;

                if (text.Length == 0)
                {
                    return current;
                }
                if (!int.TryParse(text, out value))
                {
                    Console.WriteLine("Помилка: введіть ціле число.");
                }
                else if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                }
                else
                {
                    return value;
                }
            }
        }

        // Питає дійсне число; порожній Enter лишає поточне значення
        static double ReadDoubleOrKeep(string prompt, double current, double min, double max)
        {
            while (true)
            {
                Console.Write($"{prompt} [{current:F2}]: ");
                string text = (Console.ReadLine() ?? "").Trim().Replace(',', '.');
                double value;

                if (text.Length == 0)
                {
                    return current;
                }
                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                    || double.IsNaN(value))
                {
                    Console.WriteLine("Помилка: введіть число, наприклад 2,5.");
                }
                else if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                }
                else
                {
                    return value;
                }
            }
        }

        // Питає дату й час; порожній Enter лишає поточне значення
        static DateTime ReadDateTimeOrKeep(string prompt, DateTime current)
        {
            while (true)
            {
                string shown = current.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
                Console.Write($"{prompt} [{shown}]: ");
                string text = (Console.ReadLine() ?? "").Trim();
                DateTime value;

                if (text.Length == 0)
                {
                    return current;
                }
                if (!DateTime.TryParseExact(text, "dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
                {
                    Console.WriteLine("Помилка: введіть дату й час у форматі дд.мм.рррр гг:хх, наприклад 15.11.2026 14:30.");
                }
                else if (value > DateTime.Now)
                {
                    Console.WriteLine("Помилка: дата видачі не може бути в майбутньому.");
                }
                else if (value.Year < 2000)
                {
                    Console.WriteLine("Помилка: дата надто давня.");
                }
                else
                {
                    return value;
                }
            }
        }

        // Питає «так» або «ні»; порожній Enter лишає поточне значення
        static bool ReadBoolOrKeep(string prompt, bool current)
        {
            while (true)
            {
                Console.Write($"{prompt} [{(current ? "так" : "ні")}]: ");
                string text = (Console.ReadLine() ?? "").Trim().ToLower();

                if (text.Length == 0)
                {
                    return current;
                }
                if (text == "так")
                {
                    return true;
                }
                if (text == "ні")
                {
                    return false;
                }

                Console.WriteLine("Помилка: введіть «так» або «ні».");
            }
        }

        // Змінює запис за номером: показує поточні значення в підказках, порожній Enter лишає поле як було.
        // Номер запису не редагується. Нові значення спершу збираються в змінні й лише потім пишуться в масиви
        static void ChangeIssue(string role, int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            int[] catIds, string[] catNames, bool[] catActive, int catCount,
            int count, ref bool unsaved)
        {
            if (!RequireAdmin(role))
            {
                return;
            }

            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер запису: ", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);

            if (index == -1)
            {
                Console.WriteLine($"Запису №{id} немає.");
                return;
            }

            Console.WriteLine($"Зміна запису №{id}. Порожній Enter лишає поле без змін.");

            string client = ReadNameOrKeep("Клієнт", clients[index], 2, 30);
            int modelCode = ReadCategoryCode("Модель", catIds, catNames, catActive, catCount, modelCodes[index]);
            DateTime issued = ReadDateTimeOrKeep("Дата й час видачі (дд.мм.рррр гг:хх)", issuedAt[index]);
            int rentHours = ReadIntOrKeep("Кількість годин", hours[index], 1, 72);
            double tariff = ReadDoubleOrKeep("Тариф за годину, грн", tariffs[index], 1, 1000);
            double deposit = ReadDoubleOrKeep("Застава, грн", deposits[index], 0, 10000);
            bool isReturned = ReadBoolOrKeep("Чи повернено (так/ні)", returned[index]);

            clients[index] = client;
            modelCodes[index] = modelCode;
            issuedAt[index] = issued;
            hours[index] = rentHours;
            tariffs[index] = tariff;
            deposits[index] = deposit;
            returned[index] = isReturned;

            Console.WriteLine($"Запис №{id} змінено.");
            unsaved = true;
        }

        // Видаляє запис за номером: перевіряє, питає підтвердження, зсуває всі масиви вліво й зменшує count
        static void DeleteIssue(string role, int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            ref int count, ref bool unsaved)
        {
            if (!RequireAdmin(role))
            {
                return;
            }

            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер запису для видалення: ", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);

            if (index == -1)
            {
                Console.WriteLine($"Запису №{id} немає.");
                return;
            }

            if (!ReadBool($"Видалити запис №{id} ({clients[index]})? (так/ні): "))
            {
                Console.WriteLine("Скасовано.");
                return;
            }

            // Усе, що стоїть після видаленого, зсуваємо на одну позицію вліво — у всіх масивах одразу.
            // Цикл іде до count - 1, бо на останньому витку береться i + 1
            for (int i = index; i < count - 1; i++)
            {
                ids[i] = ids[i + 1];
                modelCodes[i] = modelCodes[i + 1];
                clients[i] = clients[i + 1];
                issuedAt[i] = issuedAt[i + 1];
                hours[i] = hours[i + 1];
                tariffs[i] = tariffs[i + 1];
                deposits[i] = deposits[i + 1];
                returned[i] = returned[i + 1];
            }

            count--;
            Console.WriteLine($"Запис №{id} видалено. Залишилося записів: {count}.");
            unsaved = true;
        }

        // За один прохід масиву рахує виторг, кількість видач кожної моделі, індекси найбільшої та найменшої
        // тривалості прокату й середню тривалість. Кожна величина віддається через out; нічого не виводить
        static void CalculateTotals(int[] modelCodes, int[] hours, double[] tariffs, int count,
            int[] catIds, int catCount,
            out double revenue, out int[] modelCounts, out int maxIndex, out int minIndex, out double averageHours)
        {
            revenue = 0;
            modelCounts = new int[catCount]; // індекс = позиція моделі в довіднику
            maxIndex = -1;
            minIndex = -1;
            averageHours = 0;

            if (count == 0)
            {
                return; // порожній набір: ні max, ні min, ні середнього немає
            }

            maxIndex = 0; // максимум і мінімум починаємо з першого елемента, а не з нуля
            minIndex = 0;
            int sumHours = 0;

            for (int i = 0; i < count; i++)
            {
                revenue += CalculateCost(hours[i], tariffs[i]);

                int row = CategoryIndex(modelCodes[i], catIds, catCount);

                if (row >= 0) // код неіснуючої моделі просто не рахуємо
                {
                    modelCounts[row]++;
                }

                sumHours += hours[i];

                if (hours[i] > hours[maxIndex])
                {
                    maxIndex = i;
                }
                if (hours[i] < hours[minIndex])
                {
                    minIndex = i;
                }
            }

            averageHours = (double)sumHours / count; // count > 0 гарантовано
        }

        // Виводить підсумки: викликає CalculateTotals і сам займається виведенням
        static void ShowTotals(int[] ids, int[] modelCodes, int[] hours, double[] tariffs, int count,
            int[] catIds, string[] catNames, int catCount)
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає, підсумків немає.");
                return;
            }

            CalculateTotals(modelCodes, hours, tariffs, count, catIds, catCount,
                out double revenue, out int[] modelCounts, out int maxIndex, out int minIndex, out double averageHours);

            Console.WriteLine($"Кількість записів: {count}");
            Console.WriteLine($"Загальний виторг: {revenue:F2} грн");
            Console.WriteLine("Скільки разів брали кожну модель:");

            for (int i = 0; i < catCount; i++)
            {
                Console.WriteLine($"  {catNames[i]}: {modelCounts[i]}");
            }

            Console.WriteLine($"Найбільше годин: {hours[maxIndex]} (запис №{ids[maxIndex]})");
            Console.WriteLine($"Найменше годин: {hours[minIndex]} (запис №{ids[minIndex]})");
            Console.WriteLine($"Середня кількість годин: {averageHours:F2}");
        }

        // Повертає назву моделі за кодом; якщо коду немає у довіднику, повертає "(невідома)", а не падає
        static string CategoryName(int id, int[] catIds, string[] catNames, int catCount)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catIds[i] == id)
                {
                    return catNames[i];
                }
            }

            return "(невідома)";
        }

        // Повертає позицію моделі в довіднику за кодом або -1, якщо такого коду немає
        static int CategoryIndex(int id, int[] catIds, int catCount)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catIds[i] == id)
                {
                    return i;
                }
            }

            return -1;
        }

        // Додає модель у довідник: назва має бути унікальною (регістр не враховується)
        static void AddCategory(int[] catIds, string[] catNames, bool[] catActive,
            ref int catCount, ref int nextCatId, ref bool unsaved)
        {
            if (catCount == CatCapacity)
            {
                Console.WriteLine("Довідник заповнений.");
                return;
            }

            string name = ReadName("Назва моделі (2–30 символів): ", 2, 30, true);

            for (int i = 0; i < catCount; i++)
            {
                if (catNames[i].ToLower() == name.ToLower())
                {
                    Console.WriteLine("Така модель вже є.");
                    return;
                }
            }

            catIds[catCount] = nextCatId;
            catNames[catCount] = name;
            catActive[catCount] = true;

            catCount++;
            nextCatId++;

            Console.WriteLine($"Додано модель №{catIds[catCount - 1]} «{name}».");
            unsaved = true;
        }

        // Виводить усю довідникову таблицю разом із позначкою активності; нічого не питає
        static void ShowCategories(int[] catIds, string[] catNames, bool[] catActive, int catCount)
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }

            Console.WriteLine($"{"Код",4}  {"Назва",-18}{"Стан",-10}");

            for (int i = 0; i < catCount; i++)
            {
                string state = catActive[i] ? "активна" : "вимкнена";
                Console.WriteLine($"{catIds[i],4}  {Fit(catNames[i], 17)} {state,-10}");
            }

            Console.WriteLine($"\nПозицій: {catCount}.");
        }

        // Вимикає (active = false) або вмикає (active = true) модель за кодом. Позиція не видаляється,
        // тож записи, які на неї посилаються, не втрачають назву
        static void SetCategoryActive(int[] catIds, string[] catNames, bool[] catActive, int catCount, bool active, ref bool unsaved)
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }

            int id = ReadInt(active ? "Код моделі для вмикання: " : "Код моделі для вимкнення: ", 1, int.MaxValue);
            int index = CategoryIndex(id, catIds, catCount);

            if (index == -1)
            {
                Console.WriteLine($"Моделі з кодом {id} немає.");
                return;
            }

            if (catActive[index] == active)
            {
                Console.WriteLine(active ? "Модель уже активна." : "Модель уже вимкнена.");
                return;
            }

            catActive[index] = active;
            unsaved = true;
            Console.WriteLine(active
                ? $"Модель «{catNames[index]}» увімкнено."
                : $"Модель «{catNames[index]}» вимкнено: нові видачі її не отримають, старі записи її покажуть.");
        }

        // Підменю довідника: перегляд, додавання, вимкнення й вмикання моделей
        static void ManageCategories(string role, int[] catIds, string[] catNames, bool[] catActive,
            ref int catCount, ref int nextCatId, ref bool unsaved)
        {
            if (!RequireAdmin(role))
            {
                return;
            }

            Console.WriteLine("1 — показати довідник");
            Console.WriteLine("2 — додати модель");
            Console.WriteLine("3 — вимкнути модель");
            Console.WriteLine("4 — увімкнути модель");
            int kind = ReadInt("Дія (1–4): ", 1, 4);
            Console.WriteLine();

            switch (kind)
            {
                case 1: ShowCategories(catIds, catNames, catActive, catCount); break;
                case 2: AddCategory(catIds, catNames, catActive, ref catCount, ref nextCatId, ref unsaved); break;
                case 3: SetCategoryActive(catIds, catNames, catActive, catCount, false, ref unsaved); break;
                default: SetCategoryActive(catIds, catNames, catActive, catCount, true, ref unsaved); break;
            }
        }

        // Заповнює порожній довідник п'ятьма готовими моделями без запитів
        static void FillTestCategories(string role, int[] catIds, string[] catNames, bool[] catActive,
            ref int catCount, ref int nextCatId, ref bool unsaved)
        {
            if (!RequireAdmin(role))
            {
                return;
            }

            string[] testNames = { "Міський", "Гірський", "Шосейний", "Електровелосипед", "Дитячий" };

            for (int i = 0; i < testNames.Length && catCount < CatCapacity; i++)
            {
                catIds[catCount] = nextCatId;
                catNames[catCount] = testNames[i];
                catActive[catCount] = true;

                catCount++;
                nextCatId++;
            }

            Console.WriteLine($"Довідник моделей заповнено: {catCount} позицій.");
            unsaved = true;
        }

        // Показує перелік активних моделей і питає номер зі списку; вимкнені й неіснуючі коди відхиляє.
        // current = 0 — значення обов'язкове; інакше порожній Enter лишає поточну модель
        static int ReadCategoryCode(string prompt, int[] catIds, string[] catNames, bool[] catActive,
            int catCount, int current)
        {
            Console.WriteLine("Доступні моделі:");

            for (int i = 0; i < catCount; i++)
            {
                if (catActive[i])
                {
                    Console.WriteLine($"  {catIds[i]} — {catNames[i]}");
                }
            }

            while (true)
            {
                if (current == 0)
                {
                    Console.Write($"{prompt}: ");
                }
                else
                {
                    Console.Write($"{prompt} [{CategoryName(current, catIds, catNames, catCount)}]: ");
                }

                string text = (Console.ReadLine() ?? "").Trim();
                int value;

                if (text.Length == 0 && current != 0)
                {
                    return current;
                }
                if (!int.TryParse(text, out value))
                {
                    Console.WriteLine("Помилка: введіть номер моделі зі списку.");
                    continue;
                }

                int index = CategoryIndex(value, catIds, catCount);

                if (index == -1 || !catActive[index])
                {
                    Console.WriteLine("Помилка: такої активної моделі немає, оберіть номер зі списку.");
                }
                else
                {
                    return value;
                }
            }
        }

        // Повертає true, якщо у довіднику є хоча б одна активна модель
        static bool HasActiveCategory(bool[] catActive, int catCount)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catActive[i])
                {
                    return true;
                }
            }

            return false;
        }

        // Рахує зведену сітку: рядки — моделі з довідника, стовпці — місяці видачі (січень = 0).
        // mode = 1 — у комірці кількість записів, mode = 2 — сума годин прокату. Нічого не виводить
        static int[,] BuildGrid(int[] modelCodes, DateTime[] issuedAt, int[] hours, int count,
            int[] catIds, int catCount, int mode)
        {
            int[,] grid = new int[catCount, 12]; // новий масив уже заповнений нулями

            for (int k = 0; k < count; k++)
            {
                int row = CategoryIndex(modelCodes[k], catIds, catCount); // позиція моделі в довіднику
                int col = issuedAt[k].Month - 1;                          // місяць 1..12 → індекс 0..11

                if (row >= 0) // запис із кодом неіснуючої моделі в сітку не потрапляє
                {
                    if (mode == 1)
                    {
                        grid[row, col]++;
                    }
                    else
                    {
                        grid[row, col] += hours[k];
                    }
                }
            }

            return grid;
        }

        // Виводить сітку з підсумками: стовпець «Разом» праворуч, рядок «Разом» знизу й загальний підсумок у куті.
        // Наприкінці порівнює суму підсумків рядків із сумою підсумків стовпців
        static void PrintGrid(int[,] grid, string[] catNames)
        {
            int rows = grid.GetLength(0); // кількість рядків; grid.Length дало б кількість усіх комірок
            int cols = grid.GetLength(1);
            string[] months = { "Січ", "Лют", "Бер", "Кві", "Тра", "Чер", "Лип", "Сер", "Вер", "Жов", "Лис", "Гру" };

            Console.Write($"{"Модель",-18}");
            for (int j = 0; j < cols; j++)
            {
                Console.Write($"{months[j],5}");
            }
            Console.WriteLine($"{"Разом",8}");

            int[] colTotals = new int[cols]; // накопичувач по стовпцях — зовні циклів
            int grandTotal = 0;              // сума підсумків рядків

            for (int i = 0; i < rows; i++)
            {
                int rowTotal = 0; // оголошено всередині зовнішнього циклу: свій для кожного рядка

                Console.Write($"{Fit(catNames[i], 17)} ");
                for (int j = 0; j < cols; j++)
                {
                    Console.Write($"{grid[i, j],5}");
                    rowTotal += grid[i, j];
                    colTotals[j] += grid[i, j];
                }

                Console.WriteLine($"{rowTotal,8}"); // після внутрішнього циклу, не всередині
                grandTotal += rowTotal;
            }

            Console.Write($"{"Разом",-18}");
            int sumOfColTotals = 0;
            for (int j = 0; j < cols; j++)
            {
                Console.Write($"{colTotals[j],5}");
                sumOfColTotals += colTotals[j];
            }
            Console.WriteLine($"{grandTotal,8}");

            string verdict = grandTotal == sumOfColTotals ? "збігаються" : "НЕ збігаються — помилка в обході";
            Console.WriteLine($"\nПеревірка: сума підсумків рядків = {grandTotal}, сума підсумків стовпців = {sumOfColTotals} — {verdict}.");
        }

        // Пункт 6: питає режим і виводить зведену таблицю «модель × місяць видачі» (місяць без урахування року)
        static void ShowPivot(int[] modelCodes, DateTime[] issuedAt, int[] hours, int count,
            int[] catIds, string[] catNames, int catCount)
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник моделей порожній, зведену таблицю будувати нема з чого.");
                return;
            }
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            Console.WriteLine("1 — кількість видач");
            Console.WriteLine("2 — сума годин прокату");
            int mode = ReadInt("Режим (1–2): ", 1, 2);
            Console.WriteLine();

            Console.WriteLine(mode == 1
                ? "Зведена таблиця: кількість видач за моделями й місяцями"
                : "Зведена таблиця: сума годин прокату за моделями й місяцями");

            int[,] grid = BuildGrid(modelCodes, issuedAt, hours, count, catIds, catCount, mode);
            PrintGrid(grid, catNames);

            int skipped = 0; // записи, чия модель зникла з довідника, у сітку не потрапили
            for (int k = 0; k < count; k++)
            {
                if (CategoryIndex(modelCodes[k], catIds, catCount) == -1)
                {
                    skipped++;
                }
            }

            if (skipped > 0)
            {
                Console.WriteLine($"Не враховано записів із невідомою моделлю: {skipped}.");
            }
        }

        // Дослідження: читає рядок і виводить таблицю символів із кодами та розміром у UTF-8
        static void ExploreText()
        {
            string text = ReadText("Рядок для дослідження (1–30 символів): ", 1, 30);
            Console.WriteLine();
            ShowCharTable(text);
        }

        // Виводить для кожного символу рядка його код Unicode й кількість байтів у UTF-8, а під таблицею — підсумок.
        // Емодзі в C# — це два char (сурогатна пара), але один символ, тому пару беремо разом
        static void ShowCharTable(string text)
        {
            if (text.Length == 0)
            {
                Console.WriteLine("Рядок порожній.");
                return;
            }

            Console.WriteLine($"{"Символ",-8}{"Код",9}{"U+",10}{"Байтів",8}");

            int symbols = 0;    // скільки символів (кодових позицій) у рядку
            int totalBytes = 0; // скільки байтів вони займають у UTF-8
            int i = 0;

            while (i < text.Length)
            {
                int length = 1; // скільки значень char займає поточний символ
                int code;

                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    length = 2;
                    code = char.ConvertToUtf32(text[i], text[i + 1]);
                }
                else
                {
                    code = (int)text[i]; // char — це число: його номер у таблиці Unicode
                }

                string symbol = text.Substring(i, length);
                int bytes = Encoding.UTF8.GetByteCount(symbol);
                string shown = symbol == " " ? "пробіл" : symbol;

                Console.WriteLine($"{shown,-8}{code,9}{"U+" + code.ToString("X4"),10}{bytes,8}");

                symbols++;
                totalBytes += bytes;
                i += length;
            }

            Console.WriteLine($"\nСимволів: {symbols}; значень char (Length): {text.Length}; байтів у UTF-8: {totalBytes}.");
            Console.WriteLine($"Перевірка через GetByteCount усього рядка: {Encoding.UTF8.GetByteCount(text)} байтів.");
        }

        // Відбиток пароля: число, порахована з кодів символів. Самого пароля ніде не зберігаємо.
        // Множення на 31 робить відбиток чутливим до порядку символів: «абв» і «вба» дають різні числа.
        // Це навчальний варіант, а не справжній захист
        static int PasswordHash(string password)
        {
            int hash = 7;

            for (int i = 0; i < password.Length; i++)
            {
                // при переповненні int число просто «обертається», тому unchecked
                hash = unchecked(hash * 31 + (int)password[i]);
            }

            return hash;
        }

        // Вводить пароль, не показуючи символів: замість кожного друкує «*». Backspace стирає останній символ
        static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            string password = "";

            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true); // true — не показувати натиснуту клавішу

                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return password;
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password = password.Substring(0, password.Length - 1);
                        Console.Write("\b \b"); // крок назад, пробіл поверх зірочки, ще крок назад
                    }

                    continue;
                }

                if (char.IsControl(key.KeyChar))
                {
                    continue; // службові клавіші (Esc, Tab, стрілки) пароль не змінюють
                }

                password += key.KeyChar;
                Console.Write("*");
            }
        }

        // Якщо сховище користувачів порожнє, створює першого адміністратора (логін admin, пароль admin)
        static void EnsureFirstAdmin(int[] userIds, string[] logins, int[] hashes, string[] fullNames,
            string[] roles, bool[] userActive, ref int userCount, ref int nextUserId)
        {
            if (userCount > 0)
            {
                return;
            }

            userIds[userCount] = nextUserId;
            logins[userCount] = "admin";
            hashes[userCount] = PasswordHash("admin");
            fullNames[userCount] = "Адміністратор";
            roles[userCount] = AdminRole;
            userActive[userCount] = true;

            userCount++;
            nextUserId++;

            Console.WriteLine("Сховище користувачів було порожнім. Створено адміністратора: логін admin, пароль admin.");
            Console.WriteLine("Змініть пароль після входу.");
            Console.WriteLine();
        }

        // Реєстрація: унікальний логін (регістр не враховується), пароль не коротший за 4 символи, роль завжди «користувач».
        // Повертає true, якщо користувача створено
        static bool Register(int[] userIds, string[] logins, int[] hashes, string[] fullNames,
            string[] roles, bool[] userActive, ref int userCount, ref int nextUserId, ref bool unsaved)
        {
            if (userCount == UserCapacity)
            {
                Console.WriteLine("Більше користувачів додати не можна.");
                return false;
            }

            string login = ReadText("Логін (3–20 символів, без пробілів): ", 3, 20);

            if (login.Contains(' '))
            {
                Console.WriteLine("Логін не може містити пробілів.");
                return false;
            }

            if (login.Contains(';'))
            {
                Console.WriteLine("Логін не може містити символу «;» — це роздільник полів у файлі.");
                return false;
            }

            for (int i = 0; i < userCount; i++)
            {
                if (string.Equals(logins[i], login, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Такий логін уже зайнятий.");
                    return false;
                }
            }

            string password = ReadPassword("Пароль (не менше 4 символів): ");

            if (password.Length < 4)
            {
                Console.WriteLine("Пароль закороткий.");
                return false;
            }

            if (ReadPassword("Повторіть пароль: ") != password)
            {
                Console.WriteLine("Паролі не збігаються.");
                return false;
            }

            string fullName = ReadName("Прізвище та ім'я (2–40 символів): ", 2, 40, false);

            userIds[userCount] = nextUserId;
            logins[userCount] = login;
            hashes[userCount] = PasswordHash(password);
            fullNames[userCount] = fullName;
            roles[userCount] = UserRole; // роль не питаємо: інакше перший охочий зробив би себе адміністратором
            userActive[userCount] = true;

            userCount++;
            nextUserId++;

            Console.WriteLine($"Користувача {login} створено. Тепер можна увійти.");
            unsaved = true;
            return true;
        }

        // Вхід: порівнює логін (без урахування регістру) і відбиток пароля. Повертає індекс користувача або -1.
        // Повідомлення одне на обидва випадки, щоб стороння людина не з'ясовувала, які логіни існують
        static int Login(string[] logins, int[] hashes, bool[] userActive, int userCount)
        {
            string login = ReadText("Логін: ", 1, 20);
            string password = ReadPassword("Пароль: ");
            int hash = PasswordHash(password);

            for (int i = 0; i < userCount; i++)
            {
                if (string.Equals(logins[i], login, StringComparison.OrdinalIgnoreCase)
                    && hashes[i] == hash
                    && userActive[i])
                {
                    return i;
                }
            }

            Console.WriteLine("Неправильний логін або пароль.");
            return -1;
        }

        // Екран входу: працює, доки не буде успішного входу (повертає індекс користувача) або вибрано «вихід» (-1)
        static int AuthMenu(int[] userIds, string[] logins, int[] hashes, string[] fullNames,
            string[] roles, bool[] userActive, ref int userCount, ref int nextUserId, ref bool unsaved)
        {
            while (true)
            {
                Console.WriteLine("=== Вхід у застосунок ===");
                Console.WriteLine("1 — увійти");
                Console.WriteLine("2 — зареєструватися");
                Console.WriteLine("0 — вихід");
                Console.Write("Ваш вибір: ");
                string choice = Console.ReadLine();
                Console.WriteLine();

                if (choice == "1")
                {
                    int index = Login(logins, hashes, userActive, userCount);

                    if (index >= 0)
                    {
                        Console.WriteLine($"Вітаємо, {fullNames[index]}!");
                        Console.WriteLine();
                        return index;
                    }

                    Pause();
                }
                else if (choice == "2")
                {
                    Register(userIds, logins, hashes, fullNames, roles, userActive, ref userCount, ref nextUserId, ref unsaved);
                    Pause();
                }
                else if (choice == "0")
                {
                    return -1;
                }
                else
                {
                    ShowUnknownChoice();
                    Pause();
                }
            }
        }

        // Чи має роль права адміністратора
        static bool IsAdmin(string role)
        {
            return role == AdminRole;
        }

        // Перевірка прав усередині методу: якщо роль не адміністратор, повідомляє про відмову й повертає false
        static bool RequireAdmin(string role)
        {
            if (IsAdmin(role))
            {
                return true;
            }

            Console.WriteLine("Доступ заборонено: ця дія доступна лише адміністратору.");
            return false;
        }

        // Зміна пароля того, хто увійшов: поточний пароль перевіряється за відбитком, новий вводиться двічі
        static void ChangePassword(int[] hashes, int currentUser, ref bool unsaved)
        {
            string oldPassword = ReadPassword("Поточний пароль: ");

            if (PasswordHash(oldPassword) != hashes[currentUser])
            {
                Console.WriteLine("Поточний пароль неправильний. Пароль не змінено.");
                return;
            }

            string newPassword = ReadPassword("Новий пароль (не менше 4 символів): ");

            if (newPassword.Length < 4)
            {
                Console.WriteLine("Пароль закороткий. Пароль не змінено.");
                return;
            }

            string repeat = ReadPassword("Повторіть новий пароль: ");

            if (repeat != newPassword)
            {
                Console.WriteLine("Паролі не збігаються. Пароль не змінено.");
                return;
            }

            if (PasswordHash(newPassword) == hashes[currentUser])
            {
                Console.WriteLine("Новий пароль збігається зі старим. Пароль не змінено.");
                return;
            }

            hashes[currentUser] = PasswordHash(newPassword);
            Console.WriteLine("Пароль змінено.");
            unsaved = true;
        }

        // ---------------------------------------------------------------- CSV

        // Готує значення до запису в CSV. Якщо воно містить роздільник, лапку або кінець рядка, його беруть у лапки,
        // а лапки всередині подвоюють. Порядок важливий: спершу подвоїти, потім обгорнути — інакше щойно
        // додані зовнішні лапки теж було б подвоєно
        static string Escape(string value)
        {
            if (value == null)
            {
                return "";
            }

            if (value.Contains(Separator) || value.Contains("\"") || value.Contains("\n") || value.Contains("\r"))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }

            return value;
        }

        // Перший рядок CSV: назви стовпців. Порядок такий самий, як у RecordToCsvLine
        static string CsvHeader()
        {
            return string.Join(Separator, "Номер", "Код моделі", "Модель", "Клієнт", "Дата видачі",
                "Годин", "Тариф за годину", "Застава", "Повернено");
        }

        // Один запис як рядок CSV. Дата — з явним форматом (щоб не залежати від мови системи), дробові числа — з крапкою
        // і двома знаками, текстові поля — через Escape. «Модель» — назва з довідника, зручна для читання в Excel
        static string RecordToCsvLine(int i, int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            int[] catIds, string[] catNames, int catCount)
        {
            return string.Join(Separator,
                ids[i].ToString(),
                modelCodes[i].ToString(),
                Escape(CategoryName(modelCodes[i], catIds, catNames, catCount)),
                Escape(clients[i]),
                issuedAt[i].ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                hours[i].ToString(),
                tariffs[i].ToString("F2", CultureInfo.InvariantCulture),
                deposits[i].ToString("F2", CultureInfo.InvariantCulture),
                returned[i] ? "так" : "ні");
        }

        // Питає ім'я файлу. Enter — ім'я за замовчуванням у папці програми; просте ім'я теж шукаємо в папці програми;
        // повний або відносний шлях беремо як є. Лапки навколо шляху (їх додає «Копіювати як шлях») знімаємо
        static string ReadCsvPath(string defaultName)
        {
            Console.Write($"Файл (Enter — {defaultName} у папці програми): ");
            string input = Console.ReadLine();
            input = input == null ? "" : input.Trim().Trim('"');

            if (input.Length == 0)
            {
                return PathTo(defaultName);
            }

            if (Path.GetDirectoryName(input) == "")
            {
                return PathTo(input); // немає папки в імені — це файл у папці програми
            }

            return input;
        }

        // Експорт у CSV: заголовок і по рядку на запис. Масив рядків має розмір count + 1 (заголовок + записи).
        // Кожна ситуація має власний catch: більш конкретні типи стоять перед загальнішими
        // (FileNotFoundException і DirectoryNotFoundException успадковують IOException, тож IOException — останнім)
        static void ExportCsv(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            int[] catIds, string[] catNames, int catCount,
            int count)
        {
            string path = ReadCsvPath("export.csv");
            string[] lines = new string[count + 1];
            lines[0] = CsvHeader();

            for (int i = 0; i < count; i++)
            {
                lines[i + 1] = RecordToCsvLine(i, ids, modelCodes, clients, issuedAt, hours, tariffs, deposits, returned,
                    catIds, catNames, catCount);
            }

            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Експортовано записів: {count}.");
                Console.WriteLine("Файл: " + Path.GetFullPath(path));
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Папки не існує: " + Path.GetDirectoryName(path));
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на запис у цей файл або це папка: " + path);
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося записати файл: {e.Message}");
                Console.WriteLine("Можливо, файл відкритий в Excel — закрийте його й повторіть.");
            }
        }

        // Показує, як Escape обробляє різні значення: звичайне, з роздільником, з лапками, порожнє
        static void ShowEscapeTest()
        {
            string[] samples = { "Коваленко Олена", "Мельник; Дмитро", "Він сказав \"так\"", "" };

            Console.WriteLine("Значення -> результат Escape");
            for (int i = 0; i < samples.Length; i++)
            {
                Console.WriteLine($"[{samples[i]}] -> [{Escape(samples[i])}]");
            }
        }


        // Розбирає рядок CSV на поля з урахуванням лапок: роздільник усередині лапок не розділяє поля, а «""» — це
        // одна лапка. Записує поля в fields (скільки влізе) і повертає їхню справжню кількість, щоб
        // перевірка «полів стільки, скільки треба» працювала, навіть якщо їх більше за розмір масиву
        static int SplitCsvLine(string line, string[] fields, out bool badQuotes)
        {
            int n = 0;
            string current = "";
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current += '"'; // подвоєна лапка — це символ лапки
                            i++;
                        }
                        else
                        {
                            inQuotes = false; // закривальна лапка
                        }
                    }
                    else
                    {
                        current += c;
                    }
                }
                else if (c == '"' && current.Length == 0)
                {
                    inQuotes = true; // відкривальна лапка може бути лише на початку поля
                }
                else if (c == Separator[0])
                {
                    if (n < fields.Length)
                    {
                        fields[n] = current;
                    }

                    n++;
                    current = "";
                }
                else
                {
                    current += c;
                }
            }

            if (n < fields.Length)
            {
                fields[n] = current;
            }

            badQuotes = inQuotes; // рядок закінчився всередині лапок — лапку не закрито
            return n + 1;
        }

        // Допустиме ім'я клієнта: 2–30 символів, щонайменше дві літери, без керівних символів. На відміну від
        // LooksLikeName, дозволяє знаки пунктуації — завдяки Escape вони безпечні у файлі
        static bool IsValidClient(string client)
        {
            if (client.Length < 2 || client.Length > 30)
            {
                return false;
            }

            int letters = 0;

            for (int i = 0; i < client.Length; i++)
            {
                if (char.IsControl(client[i]))
                {
                    return false;
                }

                if (char.IsLetter(client[i]))
                {
                    letters++;
                }
            }

            return letters >= 2;
        }

        // Перевіряє один рядок CSV (уже розібраний на поля). Повертає null, якщо рядок коректний, інакше — текст
        // причини відмови. Значення полів віддає через out. Перевірки йдуть від найгрубішої до найтонкішої
        static string CheckCsvRow(string[] f, int fieldCount, bool badQuotes,
            int[] catIds, int catCount,
            out int id, out int modelCode, out string client, out DateTime issued,
            out int rentHours, out double tariff, out double deposit, out bool isReturned)
        {
            id = 0;
            modelCode = 0;
            client = "";
            issued = DateTime.MinValue;
            rentHours = 0;
            tariff = 0;
            deposit = 0;
            isReturned = false;

            if (badQuotes)
            {
                return "не закрито лапку";
            }

            if (fieldCount != 9)
            {
                return $"полів {fieldCount} замість 9";
            }

            if (!int.TryParse(f[0].Trim(), out id))
            {
                return $"номер «{f[0]}» не є числом";
            }

            if (id < 1)
            {
                return $"номер {id} має бути додатним";
            }

            if (!int.TryParse(f[1].Trim(), out modelCode))
            {
                return $"код моделі «{f[1]}» не є числом";
            }

            if (CategoryIndex(modelCode, catIds, catCount) == -1)
            {
                return $"моделі з кодом {modelCode} немає в довіднику";
            }

            client = Normalize(f[3]); // f[2] — назва моделі, вона лише для читання людиною

            if (!IsValidClient(client))
            {
                return $"клієнт «{client}» недопустимий (2–30 символів, щонайменше дві літери)";
            }

            string[] formats = { "dd.MM.yyyy HH:mm", "dd.MM.yyyy" };

            if (!DateTime.TryParseExact(f[4].Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out issued))
            {
                return $"дата «{f[4]}» не існує або записана не як дд.мм.рррр гг:хх";
            }

            if (!int.TryParse(f[5].Trim(), out rentHours))
            {
                return $"кількість годин «{f[5]}» не є числом";
            }

            if (rentHours < 1 || rentHours > 72)
            {
                return $"годин {rentHours} поза межами 1–72";
            }

            // Excel в українській мові пише дріб із комою, тому кому приймаємо нарівні з крапкою
            if (!double.TryParse(f[6].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out tariff))
            {
                return $"тариф «{f[6]}» не є числом";
            }

            if (!(tariff >= 1 && tariff <= 1000))
            {
                return "тариф поза межами 1–1000";
            }

            if (!double.TryParse(f[7].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out deposit))
            {
                return $"застава «{f[7]}» не є числом";
            }

            if (!(deposit >= 0 && deposit <= 10000))
            {
                return "застава поза межами 0–10000";
            }

            string flag = f[8].Trim().ToLower();

            if (flag == "так" || flag == "1")
            {
                isReturned = true;
            }
            else if (flag != "ні" && flag != "0")
            {
                return $"ознака повернення «{f[8]}» не «так» і не «ні»";
            }

            return null;
        }

        // Друкує звіт імпорту: підсумок і список відкинутих рядків із номером і причиною
        static void ShowImportReport(int read, int accepted, int rejected, int overflow,
            int[] badLines, string[] badReasons, int badCount)
        {
            Console.WriteLine();
            Console.WriteLine($"Прочитано рядків: {read}");
            Console.WriteLine($"Прийнято: {accepted}");
            Console.WriteLine($"Відкинуто: {rejected}");

            if (overflow > 0)
            {
                Console.WriteLine($"Не вмістилося через ліміт {Capacity} записів: {overflow} (не перевірялися)");
            }

            for (int i = 0; i < badCount; i++)
            {
                Console.WriteLine($"  рядок {badLines[i]}: {badReasons[i]}");
            }
        }

        // Читає CSV-файл у масив рядків. Кожна причина невдачі — окремий catch із власним зрозумілим повідомленням.
        // Порядок: FileNotFoundException і DirectoryNotFoundException — підкласи IOException, тому стоять раніше за нього.
        // Ні порожнього catch, ні загального перехоплення всіх винятків тут немає: невідомі помилки не маскуємо
        static bool ReadCsvLines(string path, out string[] lines)
        {
            lines = new string[0];

            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
                return true;
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine("Файл не знайдено: " + path);
                return false;
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Папки не існує: " + Path.GetDirectoryName(path));
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Немає прав на читання цього файлу або це папка: " + path);
                return false;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Файл зайнятий іншою програмою або недоступний: {e.Message}");
                Console.WriteLine("Закрийте його (наприклад, в Excel) і повторіть.");
                return false;
            }
        }

        // Імпорт із CSV. Спершу користувач обирає режим: дописати до наявних записів чи замінити всі. Файл читається
        // до будь-яких змін, тож якщо його немає, наявні дані цілі. Заголовок пропускається, кожен рядок
        // перевіряється, зіпсовані відкидаються, і наприкінці друкується звіт. Одна погана клітинка не зупиняє решту.
        // Якщо у файлі більше записів, ніж вміщує сховище, завантажується скільки влізе, решту лише рахуємо
        static void ImportCsv(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            int[] catIds, int catCount,
            ref int count, ref int nextId, ref bool unsaved)
        {
            Console.WriteLine("1 — дописати до наявних записів");
            Console.WriteLine("2 — замінити всі наявні записи");
            bool replace = ReadInt("Режим (1–2): ", 1, 2) == 2;

            if (replace && count > 0
                && !ReadBool($"Усі наявні записи ({count}) буде замінено. Продовжити? (так/ні): "))
            {
                Console.WriteLine("Скасовано.");
                return;
            }

            string path = ReadCsvPath("import.csv");
            string[] lines;

            if (!ReadCsvLines(path, out lines))
            {
                return; // файл не прочитано — нічого не змінюємо
            }

            // У режимі заміни нові записи лягають із нуля, у режимі дописування — після наявних.
            // Лічильник count оновимо лише в кінці, і лише якщо щось прийнято: порожній файл не знищить дані
            int n = replace ? 0 : count;

            int[] badLines = new int[lines.Length]; // відкинутих рядків не більше, ніж рядків у файлі
            string[] badReasons = new string[lines.Length];
            int badCount = 0;
            int read = 0;
            int accepted = 0;
            int overflow = 0;
            bool firstRow = true;
            string[] f = new string[20];

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue; // порожні рядки (зокрема останній) не рахуємо
                }

                bool badQuotes;
                int fieldCount = SplitCsvLine(lines[i], f, out badQuotes);

                if (firstRow)
                {
                    firstRow = false;
                    int probe;

                    if (!int.TryParse(f[0].Trim(), out probe))
                    {
                        continue; // перше поле першого рядка не число — це заголовок
                    }
                }

                read++;

                if (n == Capacity)
                {
                    overflow++; // місця немає: рядок лише рахуємо, щоб чесно сказати, скільки не вмістилося
                    continue;
                }

                int id;
                int modelCode;
                string client;
                DateTime issued;
                int rentHours;
                double tariff;
                double deposit;
                bool isReturned;

                string reason = CheckCsvRow(f, fieldCount, badQuotes, catIds, catCount,
                    out id, out modelCode, out client, out issued, out rentHours, out tariff, out deposit, out isReturned);

                if (reason == null && FindIndexById(ids, n, id) != -1)
                {
                    reason = $"номер {id} уже є в сховищі";
                }

                if (reason != null)
                {
                    badLines[badCount] = i + 1; // номер рядка у файлі, як його бачить користувач
                    badReasons[badCount] = reason;
                    badCount++;
                    continue;
                }

                ids[n] = id;
                modelCodes[n] = modelCode;
                clients[n] = client;
                issuedAt[n] = issued;
                hours[n] = rentHours;
                tariffs[n] = tariff;
                deposits[n] = deposit;
                returned[n] = isReturned;
                n++;
                accepted++;
            }

            if (accepted > 0)
            {
                count = n;

                if (replace)
                {
                    nextId = 1; // після заміни нумерація починається від найбільшого номера з файлу
                }

                for (int k = 0; k < count; k++)
                {
                    if (ids[k] >= nextId)
                    {
                        nextId = ids[k] + 1;
                    }
                }

                unsaved = true;
            }
            else if (replace)
            {
                Console.WriteLine("Жодного коректного рядка — наявні записи не змінено.");
            }

            ShowImportReport(read, accepted, badCount, overflow, badLines, badReasons, badCount);
        }

        // Підменю CSV (лише для адміністратора)
        static void CsvMenu(string role, int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            int[] catIds, string[] catNames, int catCount,
            ref int count, ref int nextId, ref bool unsaved)
        {
            if (!RequireAdmin(role))
            {
                return;
            }

            Console.WriteLine("1 — експорт у CSV");
            Console.WriteLine("2 — імпорт із CSV");
            Console.WriteLine("3 — перевірка Escape");
            int kind = ReadInt("Дія (1–3): ", 1, 3);
            Console.WriteLine();

            if (kind == 1)
            {
                ExportCsv(ids, modelCodes, clients, issuedAt, hours, tariffs, deposits, returned,
                    catIds, catNames, catCount, count);
            }
            else if (kind == 2)
            {
                ImportCsv(ids, modelCodes, clients, issuedAt, hours, tariffs, deposits, returned,
                    catIds, catCount, ref count, ref nextId, ref unsaved);
            }
            else
            {
                ShowEscapeTest();
            }
        }

        // Повний шлях до файлу даних: файли лежать у робочій папці програми (bin\Debug\...), а не поруч із кодом.
        // Path.Combine сам ставить правильний роздільник
        static string PathTo(string name)
        {
            return Path.Combine(AppContext.BaseDirectory, name);
        }

        // Виводить при запуску повні шляхи до файлів даних, щоб було видно, куди підуть дані
        static void ShowDataPaths()
        {
            Console.WriteLine("Файли даних:");
            Console.WriteLine("  " + PathTo("categories.txt"));
            Console.WriteLine("  " + PathTo("users.txt"));
            Console.WriteLine("  " + PathTo("records.txt"));
            Console.WriteLine();
        }

        // Перетворює запис із індексом i на один рядок файлу. Поля розділені «;»; ім'я клієнта проходить через Escape, бо з CSV могло прийти ім'я з «;» чи лапками.
        // Дата записується з явним форматом, дробові числа — з крапкою незалежно від мови системи
        static string RecordToLine(int i, int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned)
        {
            return ids[i] + ";" + modelCodes[i] + ";" + Escape(clients[i]) + ";"
                + issuedAt[i].ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) + ";"
                + hours[i] + ";"
                + tariffs[i].ToString(CultureInfo.InvariantCulture) + ";"
                + deposits[i].ToString(CultureInfo.InvariantCulture) + ";"
                + (returned[i] ? "1" : "0");
        }

        // Записує масив рядків у файл, замінюючи його вміст. Помилку диска (файл відкритий деінде, папка лише
        // для читання) повідомляє користувачеві, а не валить програму. what — що збережено, для повідомлення
        static bool WriteLinesSafe(string fileName, string[] lines, string what)
        {
            try
            {
                File.WriteAllLines(PathTo(fileName), lines, Encoding.UTF8);
                Console.WriteLine($"Збережено {what}: {lines.Length}.");
                return true;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти {fileName}: {e.Message}");
                return false;
            }
            catch (UnauthorizedAccessException e)
            {
                Console.WriteLine($"Не вдалося зберегти {fileName}: {e.Message}");
                return false;
            }
        }

        // Зберігає всі записи у records.txt: один рядок на запис. Масив рядків має розмір count, а не Capacity,
        // інакше у файл потрапила б сотня порожніх рядків
        static bool SaveRecords(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            int count)
        {
            string[] lines = new string[count];

            for (int i = 0; i < count; i++)
            {
                lines[i] = RecordToLine(i, ids, modelCodes, clients, issuedAt, hours, tariffs, deposits, returned);
            }

            return WriteLinesSafe("records.txt", lines, "записів");
        }

        // Читає всі рядки файлу. Повертає false, якщо файлу немає (перший запуск — це нормально, а не помилка)
        // або його не вдалося прочитати. currentCount — скільки елементів уже в пам'яті, для тексту повідомлення
        static bool ReadLinesSafe(string fileName, int currentCount, out string[] lines)
        {
            lines = new string[0];
            string path = PathTo(fileName);

            if (!File.Exists(path))
            {
                Console.WriteLine(currentCount == 0
                    ? $"Файл {fileName} не знайдено, починаємо з порожнього сховища."
                    : $"Файл {fileName} не знайдено, дані в пам'яті не змінено.");
                return false;
            }

            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
                return true;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати {fileName}: {e.Message}");
                return false;
            }
            catch (UnauthorizedAccessException e)
            {
                Console.WriteLine($"Не вдалося прочитати {fileName}: {e.Message}");
                return false;
            }
        }

        // Завантажує записи з records.txt. Лічильник обнуляється перед читанням (інакше записи подвоїлися б),
        // порожні рядки пропускаються, рядок із хибною кількістю полів або недопустимим значенням — теж
        // (рахуємо їх і повідомляємо), а при переповненні сховища читання зупиняється
        static void LoadRecords(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            ref int count, ref int nextId)
        {
            string[] lines;

            if (!ReadLinesSafe("records.txt", count, out lines))
            {
                return;
            }

            count = 0;
            int maxId = 0;
            int skipped = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue; // останній рядок файлу майже завжди порожній — це не запис
                }

                if (count == Capacity)
                {
                    Console.WriteLine("Файл містить більше записів, ніж вміщує сховище; зайві пропущено.");
                    break;
                }

                string[] parts = new string[20];
                bool badQuotes;
                int partCount = SplitCsvLine(lines[i], parts, out badQuotes); // розбір із лапками, як у CSV

                if (badQuotes || partCount != 8)
                {
                    skipped++; // неповний рядок: без цієї перевірки було б звернення до parts[7]
                    continue;
                }

                int id;
                int modelCode;
                int rentHours;
                double tariff;
                double deposit;
                DateTime issued;
                string client = Normalize(parts[2]);

                // TryParse замість Parse: один зіпсований рядок не повинен зупиняти завантаження решти.
                // Діапазони записано як !(x >= a && x <= b), щоб відсіяти й NaN
                if (!int.TryParse(parts[0], out id) || id < 1
                    || !int.TryParse(parts[1], out modelCode)
                    || !IsValidClient(client)
                    || !DateTime.TryParseExact(parts[3], "dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out issued)
                    || !int.TryParse(parts[4], out rentHours) || rentHours < 1 || rentHours > 72
                    || !double.TryParse(parts[5], NumberStyles.Float, CultureInfo.InvariantCulture, out tariff)
                    || !(tariff >= 1 && tariff <= 1000)
                    || !double.TryParse(parts[6], NumberStyles.Float, CultureInfo.InvariantCulture, out deposit)
                    || !(deposit >= 0 && deposit <= 10000)
                    || (parts[7] != "0" && parts[7] != "1"))
                {
                    skipped++;
                    continue;
                }

                ids[count] = id;
                modelCodes[count] = modelCode;
                clients[count] = client;
                issuedAt[count] = issued;
                hours[count] = rentHours;
                tariffs[count] = tariff;
                deposits[count] = deposit;
                returned[count] = parts[7] == "1";

                if (id > maxId)
                {
                    maxId = id;
                }

                count++;
            }

            nextId = maxId + 1; // нові записи не повинні повторювати номери, що вже є у файлі

            Console.WriteLine($"Завантажено записів: {count}.");
            if (skipped > 0)
            {
                Console.WriteLine($"Пропущено битих рядків: {skipped}.");
            }
        }

        // Зберігає довідник у categories.txt: код;назва;активна (1 або 0)
        static bool SaveCategories(int[] catIds, string[] catNames, bool[] catActive, int catCount)
        {
            string[] lines = new string[catCount];

            for (int i = 0; i < catCount; i++)
            {
                lines[i] = catIds[i] + ";" + catNames[i] + ";" + (catActive[i] ? "1" : "0");
            }

            return WriteLinesSafe("categories.txt", lines, "позицій довідника");
        }

        // Зберігає користувачів у users.txt: код;логін;відбиток пароля;прізвище та ім'я;роль;активний (1 або 0).
        // Пароль у файл не потрапляє — лише відбиток
        static bool SaveUsers(int[] userIds, string[] logins, int[] hashes, string[] fullNames,
            string[] roles, bool[] userActive, int userCount)
        {
            string[] lines = new string[userCount];

            for (int i = 0; i < userCount; i++)
            {
                lines[i] = userIds[i] + ";" + logins[i] + ";" + hashes[i] + ";" + fullNames[i] + ";"
                    + roles[i] + ";" + (userActive[i] ? "1" : "0");
            }

            return WriteLinesSafe("users.txt", lines, "користувачів");
        }

        // Зберігає всі три сутності одним викликом. Повертає true, лише якщо вдалося зберегти все
        static bool SaveAll(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned, int count,
            int[] catIds, string[] catNames, bool[] catActive, int catCount,
            int[] userIds, string[] logins, int[] hashes, string[] fullNames,
            string[] roles, bool[] userActive, int userCount)
        {
            bool ok = true;

            if (!SaveCategories(catIds, catNames, catActive, catCount))
            {
                ok = false;
            }
            if (!SaveUsers(userIds, logins, hashes, fullNames, roles, userActive, userCount))
            {
                ok = false;
            }
            if (!SaveRecords(ids, modelCodes, clients, issuedAt, hours, tariffs, deposits, returned, count))
            {
                ok = false;
            }

            if (ok)
            {
                Console.WriteLine("Усі дані збережено.");
            }

            return ok;
        }

        // Завантажує довідник із categories.txt (код, назва, активна); некоректні рядки пропускає
        static void LoadCategories(int[] catIds, string[] catNames, bool[] catActive,
            ref int catCount, ref int nextCatId)
        {
            string[] lines;

            if (!ReadLinesSafe("categories.txt", catCount, out lines))
            {
                return;
            }

            catCount = 0;
            int maxId = 0;
            int skipped = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }

                if (catCount == CatCapacity)
                {
                    Console.WriteLine("Файл містить більше позицій, ніж вміщує довідник; зайві пропущено.");
                    break;
                }

                string[] parts = lines[i].Split(';');

                if (parts.Length != 3)
                {
                    skipped++;
                    continue;
                }

                int id;
                string name = Normalize(parts[1]);

                if (!int.TryParse(parts[0], out id) || id < 1
                    || name.Length < 2 || name.Length > 30 || !LooksLikeName(name, true)
                    || (parts[2] != "0" && parts[2] != "1"))
                {
                    skipped++;
                    continue;
                }

                catIds[catCount] = id;
                catNames[catCount] = name;
                catActive[catCount] = parts[2] == "1";

                if (id > maxId)
                {
                    maxId = id;
                }

                catCount++;
            }

            nextCatId = maxId + 1;

            Console.WriteLine($"Завантажено позицій довідника: {catCount}.");
            if (skipped > 0)
            {
                Console.WriteLine($"Пропущено битих рядків у довіднику: {skipped}.");
            }
        }

        // Завантажує користувачів із users.txt; рядки з хибною роллю або порожнім логіном пропускає
        static void LoadUsers(int[] userIds, string[] logins, int[] hashes, string[] fullNames,
            string[] roles, bool[] userActive, ref int userCount, ref int nextUserId)
        {
            string[] lines;

            if (!ReadLinesSafe("users.txt", userCount, out lines))
            {
                return;
            }

            userCount = 0;
            int maxId = 0;
            int skipped = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }

                if (userCount == UserCapacity)
                {
                    Console.WriteLine("Файл містить більше користувачів, ніж вміщує сховище; зайві пропущено.");
                    break;
                }

                string[] parts = lines[i].Split(';');

                if (parts.Length != 6)
                {
                    skipped++;
                    continue;
                }

                int id;
                int hash;
                string login = parts[1].Trim();
                string fullName = Normalize(parts[3]);

                if (!int.TryParse(parts[0], out id) || id < 1
                    || login.Length < 3 || login.Length > 20 || login.Contains(' ')
                    || !int.TryParse(parts[2], out hash)
                    || fullName.Length < 2 || fullName.Length > 40 || !LooksLikeName(fullName, false)
                    || (parts[4] != AdminRole && parts[4] != UserRole)
                    || (parts[5] != "0" && parts[5] != "1"))
                {
                    skipped++;
                    continue;
                }

                userIds[userCount] = id;
                logins[userCount] = login;
                hashes[userCount] = hash;
                fullNames[userCount] = fullName;
                roles[userCount] = parts[4];
                userActive[userCount] = parts[5] == "1";

                if (id > maxId)
                {
                    maxId = id;
                }

                userCount++;
            }

            nextUserId = maxId + 1;

            Console.WriteLine($"Завантажено користувачів: {userCount}.");
            if (skipped > 0)
            {
                Console.WriteLine($"Пропущено битих рядків у користувачах: {skipped}.");
            }
        }

        // Завантажує всі три сутності. Порядок важливий: спершу довідник, потім записи, бо записи посилаються
        // на коди довідника (користувачі від них не залежать)
        static void LoadAll(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned, ref int count, ref int nextId,
            int[] catIds, string[] catNames, bool[] catActive, ref int catCount, ref int nextCatId,
            int[] userIds, string[] logins, int[] hashes, string[] fullNames,
            string[] roles, bool[] userActive, ref int userCount, ref int nextUserId)
        {
            LoadCategories(catIds, catNames, catActive, ref catCount, ref nextCatId);
            LoadUsers(userIds, logins, hashes, fullNames, roles, userActive, ref userCount, ref nextUserId);
            LoadRecords(ids, modelCodes, clients, issuedAt, hours, tariffs, deposits, returned, ref count, ref nextId);
        }

        // Шукає користувача за логіном (без урахування регістру); повертає індекс або -1
        static int FindLogin(string[] logins, int userCount, string login)
        {
            for (int i = 0; i < userCount; i++)
            {
                if (string.Equals(logins[i], login, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return -1;
        }

        // Перед виходом: якщо після останнього збереження щось змінювалося, питає, чи зберегти
        static void SaveOnExit(ref bool unsaved,
            int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned, int count,
            int[] catIds, string[] catNames, bool[] catActive, int catCount,
            int[] userIds, string[] logins, int[] hashes, string[] fullNames,
            string[] roles, bool[] userActive, int userCount)
        {
            if (!unsaved)
            {
                return;
            }

            if (!ReadBool("Є незбережені зміни. Зберегти перед виходом? (так/ні): "))
            {
                return;
            }

            if (SaveAll(ids, modelCodes, clients, issuedAt, hours, tariffs, deposits, returned, count,
                catIds, catNames, catActive, catCount,
                userIds, logins, hashes, fullNames, roles, userActive, userCount))
            {
                unsaved = false;
            }
        }
    }
}