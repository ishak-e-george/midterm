using Microsoft.Extensions.DependencyInjection;
using SchoolTimetable.Scheduling.Abstractions;

namespace SchoolTimetable.Scheduling;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSchoolTimetableScheduling(this IServiceCollection services)
    {
        services.AddScoped<ITimetableGenerationService, TimetableGenerationService>();
        return services;
    }
}
