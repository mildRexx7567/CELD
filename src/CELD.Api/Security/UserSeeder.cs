using CELD.Application.User;
using CELD.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CELD.Api.Security;

public static class UserSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<CELDDbContext>();

        var passwords = scope.ServiceProvider
            .GetRequiredService<PasswordService>();

        var adminPassword = configuration["Seed:AdminPassword"];
        var studentPassword = configuration["Seed:StudentPassword"];
        var studentNumber = configuration["Seed:StudentNumber"];

        var student2Password = configuration["Seed:Student2Password"];
        var student2Number = configuration["Seed:Student2Number"];

        if (string.IsNullOrWhiteSpace(adminPassword) ||
            string.IsNullOrWhiteSpace(studentPassword) ||
            string.IsNullOrWhiteSpace(studentNumber))
        {
            throw new InvalidOperationException(
                "Missing user seed configuration.");
        }

        if (!await db.Students.AnyAsync(
            x => x.StudentNumber == studentNumber))
        {
            throw new InvalidOperationException(
                "Student number does not exist.");
        }

        var hasStudent2Password =
            !string.IsNullOrWhiteSpace(student2Password);

        var hasStudent2Number =
            !string.IsNullOrWhiteSpace(student2Number);

        if (hasStudent2Password != hasStudent2Number)
        {
            throw new InvalidOperationException(
                "Incomplete second student configuration.");
        }

        if (hasStudent2Number)
        {
            if (student2Number == studentNumber)
            {
                throw new InvalidOperationException(
                    "Students must have different student numbers.");
            }

            if (!await db.Students.AnyAsync(
                x => x.StudentNumber == student2Number))
            {
                throw new InvalidOperationException(
                    "Second student number does not exist.");
            }
        }

        if (!await db.Users.AnyAsync(x => x.Username == "admin"))
        {
            var admin = new User
            {
                Username = "admin",
                Role = UserRole.Staff
            };

            admin.PasswordHash =
                passwords.Hash(admin, adminPassword);

            db.Users.Add(admin);
        }

        if (!await db.Users.AnyAsync(x => x.Username == "student1"))
        {
            var student = new User
            {
                Username = "student1",
                Role = UserRole.Student,
                StudentNumber = studentNumber
            };

            student.PasswordHash =
                passwords.Hash(student, studentPassword);

            db.Users.Add(student);
        }

        if (hasStudent2Number &&
            !await db.Users.AnyAsync(x => x.Username == "student2"))
        {
            var student2 = new User
            {
                Username = "student2",
                Role = UserRole.Student,
                StudentNumber = student2Number
            };

            student2.PasswordHash =
                passwords.Hash(student2, student2Password!);

            db.Users.Add(student2);
        }

        await db.SaveChangesAsync();

        Console.WriteLine("User initialization completed.");
    }
}
