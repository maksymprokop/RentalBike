using System;
using System.Globalization;
using System.Text;

namespace RentalBikes
{
    internal class Program
    {
        // Місткість сховища
        const int Capacity = 100;

        // Кількість моделей велосипедів
        const int ModelCount = 5;

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            
            int[] ids = new int[Capacity];
            int[] modelCodes = new int[Capacity];
            string[] clients = new string[Capacity];
            DateTime[] issuedAt = new DateTime[Capacity];
            int[] hours = new int[Capacity];
            double[] tariffs = new double[Capacity];
            double[] deposits = new double[Capacity];
            bool[] returned = new bool[Capacity];
            
            int count = 0;
            int nextId = 1;
            bool running = true;

            while (running)
            {
                ShowMenu();
                string choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        ShowIssues(ids, modelCodes, clients, issuedAt,
                            hours, tariffs, deposits, returned,
                            count);
                        ShowSummary(modelCodes, hours, tariffs, count);
                        Pause();
                        break;
                    case "2":
                        AddIssue(ids, modelCodes, clients, issuedAt,
                            hours, tariffs, deposits, returned,
                            ref count, ref nextId);
                        Pause();
                        break;
                    case "3": case "4": case "5": case "6": case "7": case "8": case "9":
                        ShowNotReady();
                        Pause();
                        break;
                    case "10":
                        FillTestData(ids, modelCodes, clients, issuedAt,
                            hours, tariffs, deposits, returned,
                            ref count, ref nextId);
                        Pause();
                        break;
                    case "0": running = false; break;
                    default: ShowUnknownChoice(); Pause(); break;
                }
            }

            Console.WriteLine("До побачення.");
        }

        // Виводить головне меню й запрошення до вибору
        static void ShowMenu()
        {
            Console.WriteLine("=== Прокат велосипедів ===");
            Console.WriteLine("1 — показати всі записи");
            Console.WriteLine("2 — додати запис");
            Console.WriteLine("3 — знайти за умовою");
            Console.WriteLine("4 — змінити запис");
            Console.WriteLine("5 — видалити запис");
            Console.WriteLine("6 — зведена таблиця");
            Console.WriteLine("7 — зберегти у файл");
            Console.WriteLine("8 — завантажити з файлу");
            Console.WriteLine("9 — експорт у CSV");
            Console.WriteLine("10 — заповнити тестовими записами");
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

        // Питає рядок довжиною від minLength до maxLength символів
        static string ReadText(string prompt, int minLength, int maxLength)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim();

                if (text.Length >= minLength && text.Length <= maxLength)
                {
                    return text;
                }

                Console.WriteLine($"Помилка: потрібно від {minLength} до {maxLength} символів.");
            }
        }

        // Питає «так» або «ні» й повертає true для «так»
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
        
        static void AddIssue(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            ref int count, ref int nextId)
        {
            if (count == Capacity)
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }

            string client = ReadText("Клієнт (2–20 символів): ", 2, 20);
            int modelCode = ReadInt($"Код моделі велосипеда (1–{ModelCount}): ", 1, ModelCount);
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
        }

        // Виводить усі записи таблицею з вирівняними стовпцями; нічого не питає
        static void ShowIssues(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            int count)
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            Console.WriteLine($"{"№",4}  {"Клієнт",-20}{"Модель",7}  {"Видано",-17}{"Годин",6}{"Тариф",9}{"Застава",9}{"Повернено",11}");
            
            for (int i = 0; i < count; i++)
            {
                string stamp = issuedAt[i].ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
                string mark = returned[i] ? "так" : "ні";
                Console.WriteLine($"{ids[i],4}  {clients[i],-20}{modelCodes[i],7}  {stamp,-17}{hours[i],6}{tariffs[i],9:F2}{deposits[i],9:F2}{mark,11}");
            }

            Console.WriteLine($"\nЗаписів: {count}.");
        }

        // Заповнює сховище шістьма готовими записами без запитів; зупиняється, якщо місця немає
        static void FillTestData(int[] ids, int[] modelCodes, string[] clients, DateTime[] issuedAt,
            int[] hours, double[] tariffs, double[] deposits, bool[] returned,
            ref int count, ref int nextId)
        {
            string[] testClients = { "Коваленко Олена", "Шевченко Андрій", "Бондаренко Ірина", "Мельник Дмитро", "Ткачук Марія", "Петренко Сергій" };
            int[] testModels = { 1, 2, 1, 4, 3, 2 };
            DateTime[] testDates =
            {
                new DateTime(2026, 11, 2, 10, 30, 0),
                new DateTime(2026, 11, 5, 9, 0, 0),
                new DateTime(2026, 11, 9, 15, 15, 0),
                new DateTime(2026, 11, 12, 12, 0, 0),
                new DateTime(2026, 11, 16, 17, 45, 0),
                new DateTime(2026, 11, 20, 11, 20, 0)
            };
            int[] testHours = { 2, 3, 1, 5, 4, 2 };
            double[] testTariffs = { 30, 45, 30, 90, 60, 45 };
            double[] testDeposits = { 200, 300, 200, 500, 400, 300 };
            bool[] testReturned = { true, true, false, true, false, true };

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
        }

        // Повертає вартість прокату: кількість годин, помножена на тариф
        static double CalculateCost(double hours, double tariff)
        {
            return hours * tariff;
        }

        // Повертає загальний виторг: суму вартості всіх видач
        static double CalculateRevenue(int[] hours, double[] tariffs, int count)
        {
            double total = 0; // накопичувач оголошено до циклу

            for (int i = 0; i < count; i++)
            {
                total += CalculateCost(hours[i], tariffs[i]);
            }

            return total;
        }

        // Повертає, скільки разів брали модель із кодом modelCode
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
        static void ShowSummary(int[] modelCodes, int[] hours, double[] tariffs, int count)
        {
            if (count == 0)
            {
                return; // порожнє сховище вже пояснив метод виведення таблиці
            }

            Console.WriteLine($"Загальний виторг: {CalculateRevenue(hours, tariffs, count):F2} грн.");
            Console.WriteLine("Скільки разів брали кожну модель:");

            for (int code = 1; code <= ModelCount; code++)
            {
                Console.WriteLine($"  модель {code}: {CountByModel(modelCodes, count, code)}");
            }
        }
    }
}