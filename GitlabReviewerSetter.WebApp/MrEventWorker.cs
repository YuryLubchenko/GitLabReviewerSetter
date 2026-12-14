using System.Threading.Channels;
using GitlabReviewerSetter.WebApp.ReviewerAssignment;
using GitlabReviewerSetter.WebApp.WebhookModels;

namespace GitlabReviewerSetter.WebApp;

public sealed class MrEventWorker(Channel<SetReviewersData> ch, IServiceProvider sp, ILogger<MrEventWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await foreach (var data in ch.Reader.ReadAllAsync(ct))
        {
            try
            {
                var e = data.MrEvent;

                var a = e.ObjectAttributes;
                var becameReady = (a.Action == "open" && !a.Draft)
                                  || (a.Action == "update" && e.Changes?.Draft is { Previous: true, Current: false });

                if (!becameReady) continue;

                var assignmentService = sp.GetRequiredService<ReviewerAssignmentService>();
                _ = await assignmentService.AssignAsync(e, data.TeamGroupId, ct);
            }
            catch (Exception ex) { log.LogError(ex, "Failed processing MR event"); }
        }
    }
}