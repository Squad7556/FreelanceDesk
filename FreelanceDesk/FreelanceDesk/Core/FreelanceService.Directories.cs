using FreelanceDesk.Models;
using FreelanceDesk.Validation;

namespace FreelanceDesk.Core;

/// <summary>Команди довідників клієнтів і виконавців.</summary>
public sealed partial class FreelanceService
{
    // ---------- Клієнти ----------

    public Guid AddClient(Client client)
    {
        ValidateClient(client);
        var copy = Copy(client);
        copy.Phone = InputRules.NormalizePhone(copy.Phone);
        Write(s => s.Clients.Add(copy));
        return copy.Id;
    }

    public void UpdateClient(Client client)
    {
        ValidateClient(client);
        Write(s =>
        {
            var target = Require(s.Clients, client.Id, "Клієнта");
            target.Kind = client.Kind;
            target.CompanyName = client.Kind == ClientKind.Company ? client.CompanyName.Trim() : "";
            target.FullName = client.FullName;
            target.Phone = InputRules.NormalizePhone(client.Phone);
            target.Email = client.Email.Trim();
            target.Notes = client.Notes.Trim();
        });
    }

    public void SetClientActive(Guid id, bool active)
    {
        Write(s =>
        {
            var client = Require(s.Clients, id, "Клієнта");
            if (!active && s.Projects.Any(p => p.ClientId == id && p.IsOpen))
                throw new DomainException(
                    $"Клієнт {client.FullName} має незакриті проєкти. Завершіть або скасуйте їх перед архівацією.");
            client.IsActive = active;
        });
    }

    public void DeleteClient(Guid id)
    {
        Write(s =>
        {
            var client = Require(s.Clients, id, "Клієнта");
            if (s.Projects.Any(p => p.ClientId == id))
                throw new DomainException($"Клієнт {client.FullName} має проєкти, тому його можна лише архівувати.");
            s.Clients.Remove(client);
        });
    }

    /// <summary>Шукає іншого клієнта з тим самим телефоном або електронною адресою.</summary>
    public Client? FindSimilarClient(string phone, string email, Guid? excludeId) =>
        Read(s => s.Clients.FirstOrDefault(c => c.Id != excludeId &&
            (InputRules.SamePhone(c.Phone, phone) || InputRules.SameText(c.Email, email))));

    private static void ValidateClient(Client client)
    {
        Guard.Required(client.FullName, "ПІБ контактної особи");
        if (client.Kind == ClientKind.Company)
            Guard.Required(client.CompanyName, "Назва компанії");
        if (!InputRules.IsValidPhone(client.Phone, out var phoneError))
            throw new DomainException(phoneError);
        if (!InputRules.IsValidEmail(client.Email))
            throw new DomainException("Електронна адреса має формат name@domain.com.");
    }

    // ---------- Виконавці ----------

    public Guid AddFreelancer(Freelancer freelancer)
    {
        ValidateFreelancer(freelancer);
        var copy = Copy(freelancer);
        copy.Phone = InputRules.NormalizePhone(copy.Phone);
        Write(s => s.Freelancers.Add(copy));
        return copy.Id;
    }

    public void UpdateFreelancer(Freelancer freelancer)
    {
        ValidateFreelancer(freelancer);
        Write(s =>
        {
            var target = Require(s.Freelancers, freelancer.Id, "Виконавця");
            var active = WorkloadRules.ActiveTaskCount(s.Tasks, target.Id);
            if (freelancer.MaxActiveTasks < active)
                throw new DomainException(
                    $"Ліміт не може бути меншим за поточну кількість активних завдань ({active}).");
            target.FullName = freelancer.FullName;
            target.Specialization = freelancer.Specialization;
            target.Skills = freelancer.Skills.Trim();
            target.HourlyRate = freelancer.HourlyRate;
            target.MaxActiveTasks = freelancer.MaxActiveTasks;
            target.Phone = InputRules.NormalizePhone(freelancer.Phone);
            target.Email = freelancer.Email.Trim();
            target.Notes = freelancer.Notes.Trim();
        });
    }

    public void SetFreelancerActive(Guid id, bool active)
    {
        Write(s =>
        {
            var freelancer = Require(s.Freelancers, id, "Виконавця");
            var activeTasks = WorkloadRules.ActiveTaskCount(s.Tasks, id);
            if (!active && activeTasks > 0)
                throw new DomainException(
                    $"Виконавець {freelancer.FullName} має {activeTasks} активних завдань. Перепризначте їх перед архівацією.");
            freelancer.IsActive = active;
        });
    }

    public void DeleteFreelancer(Guid id)
    {
        Write(s =>
        {
            var freelancer = Require(s.Freelancers, id, "Виконавця");
            if (s.Tasks.Any(t => t.FreelancerId == id) ||
                s.Payments.OfType<FreelancerPayout>().Any(p => p.FreelancerId == id))
                throw new DomainException(
                    $"Виконавець {freelancer.FullName} має історію завдань або виплат, тому його можна лише архівувати.");
            s.Freelancers.Remove(freelancer);
        });
    }

    private static void ValidateFreelancer(Freelancer freelancer)
    {
        Guard.Required(freelancer.FullName, "ПІБ");
        Guard.Required(freelancer.Specialization, "Спеціалізація");
        if (!InputRules.IsValidPhone(freelancer.Phone, out var phoneError))
            throw new DomainException(phoneError);
        if (!InputRules.IsValidEmail(freelancer.Email))
            throw new DomainException("Електронна адреса має формат name@domain.com.");
    }
}
