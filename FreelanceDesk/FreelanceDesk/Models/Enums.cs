namespace FreelanceDesk.Models;

/// <summary>Тип клієнта: приватна особа або компанія.</summary>
public enum ClientKind { Individual, Company }

/// <summary>Стан проєкту в його життєвому циклі.</summary>
public enum ProjectStatus { Draft, Active, OnHold, Completed, Cancelled }

/// <summary>Стан завдання на дошці.</summary>
public enum WorkStatus { New, InProgress, Review, Done, Cancelled }

/// <summary>Пріоритет завдання.</summary>
public enum TaskPriority { Low, Normal, High, Critical }

/// <summary>Стан оплати.</summary>
public enum PaymentStatus { Pending, Paid, Cancelled }

/// <summary>Спосіб проведення оплати.</summary>
public enum PaymentMethod { BankTransfer, Card, PaymentService, Cash }

/// <summary>Етап оплати клієнтом.</summary>
public enum PaymentStage { Advance, Milestone, Final }

/// <summary>Українські підписи значень перелічуваних типів для інтерфейсу та звітів.</summary>
public static class EnumNames
{
    public static string Name(this ClientKind kind) => kind switch
    {
        ClientKind.Company => "Компанія",
        _ => "Фізична особа"
    };

    public static string Name(this ProjectStatus status) => status switch
    {
        ProjectStatus.Draft => "Чернетка",
        ProjectStatus.Active => "Активний",
        ProjectStatus.OnHold => "Призупинено",
        ProjectStatus.Completed => "Завершено",
        ProjectStatus.Cancelled => "Скасовано",
        _ => status.ToString()
    };

    public static string Name(this WorkStatus status) => status switch
    {
        WorkStatus.New => "Нове",
        WorkStatus.InProgress => "В роботі",
        WorkStatus.Review => "На перевірці",
        WorkStatus.Done => "Виконано",
        WorkStatus.Cancelled => "Скасовано",
        _ => status.ToString()
    };

    public static string Name(this TaskPriority priority) => priority switch
    {
        TaskPriority.Low => "Низький",
        TaskPriority.Normal => "Звичайний",
        TaskPriority.High => "Високий",
        TaskPriority.Critical => "Критичний",
        _ => priority.ToString()
    };

    public static string Name(this PaymentStatus status) => status switch
    {
        PaymentStatus.Pending => "Очікується",
        PaymentStatus.Paid => "Оплачено",
        PaymentStatus.Cancelled => "Скасовано",
        _ => status.ToString()
    };

    public static string Name(this PaymentMethod method) => method switch
    {
        PaymentMethod.BankTransfer => "Банківський переказ",
        PaymentMethod.Card => "Картка",
        PaymentMethod.PaymentService => "Платіжний сервіс",
        PaymentMethod.Cash => "Готівка",
        _ => method.ToString()
    };

    public static string Name(this PaymentStage stage) => stage switch
    {
        PaymentStage.Advance => "Аванс",
        PaymentStage.Milestone => "Проміжний етап",
        PaymentStage.Final => "Фінальний розрахунок",
        _ => stage.ToString()
    };
}
