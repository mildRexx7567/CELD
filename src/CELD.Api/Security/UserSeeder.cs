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

        await db.SaveChangesAsync();

        Console.WriteLine("User initialization completed.");
    }
}
