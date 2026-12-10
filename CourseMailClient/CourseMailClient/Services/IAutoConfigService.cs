using CourseMailClient.Models;

namespace CourseMailClient.Services;

public interface IAutoConfigService
{
    // Повертає null, якщо провайдер невідомий
    ProviderProfile Detect(string email);
}
