using System.ComponentModel;

namespace FreelanceDesk.Core;

// Рядки для таблиць DataGridView. Атрибут DisplayName задає заголовок стовпця,
// а Browsable(false) приховує службовий ідентифікатор.

public sealed record ProjectRow(
    [property: Browsable(false)] Guid Id,
    [property: DisplayName("Проєкт")] string Title,
    [property: DisplayName("Клієнт")] string Client,
    [property: DisplayName("Стан")] string Status,
    [property: DisplayName("Початок")] DateTime Start,
    [property: DisplayName("Дедлайн")] DateTime Deadline,
    [property: DisplayName("Бюджет, грн")] decimal Budget,
    [property: DisplayName("Отримано, грн")] decimal Received,
    [property: DisplayName("Прогрес, %")] decimal Progress,
    [property: DisplayName("Завдання")] string Tasks);

public sealed record TaskRow(
    [property: Browsable(false)] Guid Id,
    [property: DisplayName("Завдання")] string Title,
    [property: DisplayName("Виконавець")] string Freelancer,
    [property: DisplayName("Стан")] string Status,
    [property: DisplayName("Пріоритет")] string Priority,
    [property: DisplayName("Дедлайн")] DateTime Deadline,
    [property: DisplayName("Оцінка, год")] decimal Estimate,
    [property: DisplayName("Витрачено, год")] decimal Logged,
    [property: DisplayName("Вартість, грн")] decimal Cost);

public sealed record PaymentRow(
    [property: Browsable(false)] Guid Id,
    [property: DisplayName("Дата")] DateTime Date,
    [property: DisplayName("Тип")] string Kind,
    [property: DisplayName("Проєкт")] string Project,
    [property: DisplayName("Платник / отримувач")] string Counterparty,
    [property: DisplayName("Сума, грн")] decimal Amount,
    [property: DisplayName("Спосіб")] string Method,
    [property: DisplayName("Стан")] string Status,
    [property: DisplayName("Коментар")] string Comment);

public sealed record ClientRow(
    [property: Browsable(false)] Guid Id,
    [property: DisplayName("Клієнт")] string Name,
    [property: DisplayName("Тип")] string Kind,
    [property: DisplayName("Телефон")] string Phone,
    [property: DisplayName("Ел. пошта")] string Email,
    [property: DisplayName("Проєктів")] int Projects,
    [property: DisplayName("Відкритих")] int OpenProjects,
    [property: DisplayName("Стан")] string State);

public sealed record FreelancerRow(
    [property: Browsable(false)] Guid Id,
    [property: DisplayName("Виконавець")] string Name,
    [property: DisplayName("Спеціалізація")] string Specialization,
    [property: DisplayName("Ставка, грн/год")] decimal Rate,
    [property: DisplayName("Активних завдань")] string Load,
    [property: DisplayName("Телефон")] string Phone,
    [property: DisplayName("Ел. пошта")] string Email,
    [property: DisplayName("Стан")] string State);

public sealed record WorkloadRow(
    [property: Browsable(false)] Guid Id,
    [property: DisplayName("Виконавець")] string Name,
    [property: DisplayName("Спеціалізація")] string Specialization,
    [property: DisplayName("Активних")] int Active,
    [property: DisplayName("Виконано")] int Done,
    [property: DisplayName("Витрачено, год")] decimal Logged,
    [property: DisplayName("Залишок, год")] decimal Remaining,
    [property: DisplayName("Нараховано, грн")] decimal Earned,
    [property: DisplayName("Виплачено, грн")] decimal Paid,
    [property: DisplayName("Борг, грн")] decimal Owed);

public sealed record ProjectFinanceRow(
    [property: Browsable(false)] Guid Id,
    [property: DisplayName("Проєкт")] string Title,
    [property: DisplayName("Клієнт")] string Client,
    [property: DisplayName("Стан")] string Status,
    [property: DisplayName("Бюджет, грн")] decimal Budget,
    [property: DisplayName("Отримано, грн")] decimal Received,
    [property: DisplayName("Очікується, грн")] decimal Pending,
    [property: DisplayName("Вартість робіт, грн")] decimal Labor,
    [property: DisplayName("Виплачено, грн")] decimal PaidOut,
    [property: DisplayName("Маржа, грн")] decimal Margin,
    [property: DisplayName("Прогрес, %")] decimal Progress);

public sealed record DeadlineRow(
    [property: Browsable(false)] Guid Id,
    [property: DisplayName("Дедлайн")] DateTime Deadline,
    [property: DisplayName("Днів")] int DaysLeft,
    [property: DisplayName("Завдання")] string Title,
    [property: DisplayName("Проєкт")] string Project,
    [property: DisplayName("Виконавець")] string Freelancer,
    [property: DisplayName("Стан")] string Status);

/// <summary>Показники сторінки «Огляд».</summary>
public sealed record DashboardStats(
    int ActiveProjects,
    int TasksInWork,
    int OverdueTasks,
    decimal IncomeThisMonth,
    decimal ClientDebt,
    decimal FreelancerDebt);
