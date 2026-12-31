namespace HaaF.Web.HaaS;

public interface IHaaSClient
{
    Task<HaaSQueryResult> GetDateMapAsync(string from, string through, string hemisphere, CancellationToken cancellationToken);
}
