namespace GitlabReviewerSetter.WebApp.GitLabApi;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddGitLabClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient<GitLabClient>(c =>
        {
            c.BaseAddress = new Uri($"{configuration["GitLabOptions:Url"]!}/api/v4/");
            c.DefaultRequestHeaders.Add("PRIVATE-TOKEN", configuration["GitLabOptions:Token"]);
        });

        return services;
    }
}