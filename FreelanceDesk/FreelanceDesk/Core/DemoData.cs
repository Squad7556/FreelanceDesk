using FreelanceDesk.Models;

namespace FreelanceDesk.Core;

/// <summary>Демонстраційний набір даних для першого запуску. Дати задаються відносно поточного дня.</summary>
public static class DemoData
{
    public const string DemoLogin = "admin";
    public const string DemoPassword = "admin123";

    public static AppState Create(DateTime today)
    {
        var t = today.Date;
        var state = new AppState();

        var (hash, salt) = PasswordSecurity.Create(DemoPassword);
        state.Accounts.Add(new UserAccount
        {
            Login = DemoLogin, DisplayName = "Менеджер проєктів", PasswordHash = hash, PasswordSalt = salt
        });

        // Клієнти
        var smart = AddClient(state, "Коваленко Андрій Петрович", "+380 67 214 55 10", "a.kovalenko@smartretail.ua", ClientKind.Company, "ТОВ «Смарт Ритейл»");
        var melnychuk = AddClient(state, "Мельничук Олена Ігорівна", "+380 50 318 22 47", "olena.melnychuk@gmail.com");
        var coffee = AddClient(state, "Бондар Сергій Васильович", "+380 96 441 09 83", "zerno.coffee@ukr.net", ClientKind.Company, "Кав’ярня «Зерно»");
        var agro = AddClient(state, "Шевчук Ірина Миколаївна", "+380 63 125 77 31", "i.shevchuk@agrolog.com.ua", ClientKind.Company, "ТОВ «АгроЛогістик»");
        var tkachenko = AddClient(state, "Ткаченко Максим Олегович", "+380 73 902 14 66", "");

        // Виконавці
        var lytvynenko = AddFreelancer(state, "Литвиненко Артем Сергійович", "Розробник C#/.NET", 450, 5, "C#, WinForms, SQL, REST API", "+380 67 550 31 20", "artem.lytvynenko@gmail.com");
        var hnatiuk = AddFreelancer(state, "Гнатюк Вікторія Андріївна", "Дизайнер UI/UX", 380, 4, "Figma, прототипування, дизайн-системи", "+380 50 227 64 18", "v.hnatiuk@design.ua");
        var savchuk = AddFreelancer(state, "Савчук Денис Олександрович", "Веб-розробник", 420, 5, "HTML, CSS, JavaScript, React", "+380 93 711 08 45", "denys.savchuk@ukr.net");
        var romanenko = AddFreelancer(state, "Романенко Юлія Петрівна", "Тестувальник", 300, 6, "ручне тестування, тест-кейси, звіти про дефекти", "+380 66 402 19 73", "yu.romanenko@gmail.com");
        var kravchuk = AddFreelancer(state, "Кравчук Богдан Ігорович", "Копірайтер", 250, 4, "SEO-тексти, контент для соцмереж", "+380 97 860 52 34", "b.kravchuk@meta.ua");
        var oliinyk = AddFreelancer(state, "Олійник Марина Вікторівна", "Маркетолог", 350, 3, "SMM, таргетована реклама, аналітика", "+380 68 345 90 12", "marina.oliinyk@gmail.com");

        // 1. Активний проєкт інтернет-магазину
        var shop = AddProject(state, smart, "Інтернет-магазин побутової техніки", "Каталог, кошик, оплата онлайн і адмін-панель для менеджерів магазину.",
            120_000, t.AddDays(-45), t.AddDays(30), ProjectStatus.Active);
        AddTask(state, shop, hnatiuk, "Прототип каталогу", 16, 18, t.AddDays(-30), WorkStatus.Done, TaskPriority.High);
        AddTask(state, shop, hnatiuk, "Дизайн карток товарів", 12, 12, t.AddDays(-20), WorkStatus.Done);
        AddTask(state, shop, savchuk, "Верстка каталогу", 24, 22, t.AddDays(2), WorkStatus.Review, TaskPriority.High);
        AddTask(state, shop, savchuk, "Кошик і оформлення замовлення", 32, 14, t.AddDays(10), WorkStatus.InProgress, TaskPriority.Critical);
        AddTask(state, shop, lytvynenko, "Інтеграція з платіжним сервісом", 20, 0, t.AddDays(18), WorkStatus.New, TaskPriority.High);
        AddTask(state, shop, romanenko, "Тестування оформлення замовлення", 10, 0, t.AddDays(25), WorkStatus.New);
        AddTask(state, shop, kravchuk, "Тексти для категорій каталогу", 8, 3, t.AddDays(-2), WorkStatus.InProgress, TaskPriority.Low);
        AddClientPayment(state, shop, 36_000, t.AddDays(-44), PaymentStage.Advance, PaymentStatus.Paid, "Аванс 30 %");
        AddClientPayment(state, shop, 30_000, t.AddDays(5), PaymentStage.Milestone, PaymentStatus.Pending, "Після здачі каталогу");
        AddPayout(state, shop, hnatiuk, 6_840, t.AddDays(-28), PaymentStatus.Paid, "Прототип каталогу");

        // 2. Мобільний застосунок
        var app = AddProject(state, coffee, "Мобільний застосунок для кав’ярні", "Застосунок із меню, програмою лояльності та попереднім замовленням.",
            85_000, t.AddDays(-20), t.AddDays(40), ProjectStatus.Active);
        AddTask(state, app, lytvynenko, "Збір вимог до застосунку", 6, 6, t.AddDays(-14), WorkStatus.Done);
        AddTask(state, app, hnatiuk, "UI-кит застосунку", 20, 9, t.AddDays(5), WorkStatus.InProgress, TaskPriority.High);
        AddTask(state, app, lytvynenko, "API програми лояльності", 30, 12, t.AddDays(15), WorkStatus.InProgress, TaskPriority.High);
        AddTask(state, app, romanenko, "Сценарії тестування застосунку", 8, 0, t.AddDays(30), WorkStatus.New);
        AddClientPayment(state, app, 25_500, t.AddDays(-19), PaymentStage.Advance, PaymentStatus.Paid, "Аванс");

        // 3. Завершений проєкт
        var stock = AddProject(state, agro, "Облікова система складу", "Настільна система приймання, відвантаження та звітів залишків.",
            150_000, t.AddDays(-90), t.AddDays(-5), ProjectStatus.Completed);
        stock.ClosedAt = t.AddDays(-6);
        AddTask(state, stock, lytvynenko, "Аналіз процесів складу", 12, 14, t.AddDays(-80), WorkStatus.Done);
        AddTask(state, stock, lytvynenko, "Модуль приймання товарів", 40, 44, t.AddDays(-50), WorkStatus.Done, TaskPriority.High);
        AddTask(state, stock, lytvynenko, "Звіти залишків", 24, 20, t.AddDays(-25), WorkStatus.Done);
        AddTask(state, stock, romanenko, "Регресійне тестування", 16, 18, t.AddDays(-10), WorkStatus.Done);
        AddClientPayment(state, stock, 45_000, t.AddDays(-88), PaymentStage.Advance, PaymentStatus.Paid, "Аванс");
        AddClientPayment(state, stock, 60_000, t.AddDays(-40), PaymentStage.Milestone, PaymentStatus.Paid, "Модуль приймання");
        AddClientPayment(state, stock, 45_000, t.AddDays(-6), PaymentStage.Final, PaymentStatus.Paid, "Остаточний розрахунок");
        AddPayout(state, stock, lytvynenko, 30_000, t.AddDays(-30), PaymentStatus.Paid, "Аналіз і модуль приймання");
        AddPayout(state, stock, romanenko, 5_400, t.AddDays(-5), PaymentStatus.Paid, "Регресійне тестування");

        // 4. Рекламна кампанія
        var promo = AddProject(state, melnychuk, "Рекламна кампанія запуску бренду", "Стратегія, контент і таргетована реклама для бренду натуральної косметики.",
            40_000, t.AddDays(-10), t.AddDays(20), ProjectStatus.Active);
        AddTask(state, promo, oliinyk, "Стратегія кампанії", 10, 9, t.AddDays(1), WorkStatus.Review, TaskPriority.High);
        AddTask(state, promo, kravchuk, "Пости для соцмереж", 12, 4, t.AddDays(8), WorkStatus.InProgress);
        AddTask(state, promo, oliinyk, "Налаштування таргетингу", 8, 0, t.AddDays(12), WorkStatus.New);
        AddClientPayment(state, promo, 12_000, t.AddDays(-9), PaymentStage.Advance, PaymentStatus.Paid, "Аванс");

        // 5. Чернетка
        AddProject(state, smart, "Корпоративний сайт", "Сайт компанії з розділами послуг, вакансій і контактів.",
            60_000, t.AddDays(7), t.AddDays(60), ProjectStatus.Draft);

        // 6. Скасований проєкт
        var landing = AddProject(state, tkachenko, "Лендинг для онлайн-курсу", "Односторінковий сайт для продажу курсу.",
            18_000, t.AddDays(-60), t.AddDays(-30), ProjectStatus.Cancelled);
        landing.ClosedAt = t.AddDays(-50);
        landing.CloseReason = "Клієнт відмовився від запуску курсу.";
        AddTask(state, landing, hnatiuk, "Дизайн лендингу", 10, 2, t.AddDays(-40), WorkStatus.Cancelled);
        AddClientPayment(state, landing, 5_000, t.AddDays(-58), PaymentStage.Advance, PaymentStatus.Paid, "Аванс");

        // 7. Призупинений проєкт
        var bot = AddProject(state, agro, "Чат-бот підтримки клієнтів", "Бот для відповідей на типові запитання та передавання звернень у CRM.",
            70_000, t.AddDays(-15), t.AddDays(25), ProjectStatus.OnHold);
        AddTask(state, bot, kravchuk, "Сценарії діалогів", 6, 6, t.AddDays(-5), WorkStatus.Done);
        AddTask(state, bot, lytvynenko, "Інтеграція з CRM", 24, 0, t.AddDays(20), WorkStatus.New);
        AddClientPayment(state, bot, 21_000, t.AddDays(-14), PaymentStage.Advance, PaymentStatus.Paid, "Аванс");

        return state;
    }

    private static Client AddClient(AppState s, string name, string phone, string email,
        ClientKind kind = ClientKind.Individual, string company = "")
    {
        var c = new Client { FullName = name, Phone = phone, Email = email, Kind = kind, CompanyName = company };
        s.Clients.Add(c);
        return c;
    }

    private static Freelancer AddFreelancer(AppState s, string name, string spec, decimal rate, int max,
        string skills, string phone, string email)
    {
        var f = new Freelancer
        {
            FullName = name, Specialization = spec, HourlyRate = rate, MaxActiveTasks = max,
            Skills = skills, Phone = phone, Email = email
        };
        s.Freelancers.Add(f);
        return f;
    }

    private static Project AddProject(AppState s, Client client, string title, string description,
        decimal budget, DateTime start, DateTime deadline, ProjectStatus status)
    {
        var p = new Project
        {
            ClientId = client.Id, Title = title, Description = description, Budget = budget,
            StartDate = start, Deadline = deadline, Status = status, CreatedAt = start.AddDays(-2).AddHours(10)
        };
        s.Projects.Add(p);
        return p;
    }

    private static void AddTask(AppState s, Project p, Freelancer f, string title, decimal estimate,
        decimal logged, DateTime deadline, WorkStatus status, TaskPriority priority = TaskPriority.Normal)
    {
        s.Tasks.Add(new ProjectTask
        {
            ProjectId = p.Id, FreelancerId = f.Id, Title = title, EstimateHours = estimate, LoggedHours = logged,
            Deadline = deadline, Status = status, Priority = priority, CreatedAt = p.StartDate.AddHours(11),
            CompletedAt = status == WorkStatus.Done ? deadline.AddHours(-6) : null
        });
    }

    private static void AddClientPayment(AppState s, Project p, decimal amount, DateTime date,
        PaymentStage stage, PaymentStatus status, string comment)
    {
        s.Payments.Add(new ClientPayment
        {
            ProjectId = p.Id, ClientId = p.ClientId, Amount = amount, Date = date, Stage = stage,
            Status = status, Comment = comment, PaidAt = status == PaymentStatus.Paid ? date.AddHours(12) : null
        });
    }

    private static void AddPayout(AppState s, Project p, Freelancer f, decimal amount, DateTime date,
        PaymentStatus status, string comment)
    {
        s.Payments.Add(new FreelancerPayout
        {
            ProjectId = p.Id, FreelancerId = f.Id, Amount = amount, Date = date, Status = status,
            Method = PaymentMethod.Card, Comment = comment, PaidAt = status == PaymentStatus.Paid ? date.AddHours(15) : null
        });
    }
}
