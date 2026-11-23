namespace Taqnyat.AspNetCore.Sms.Services;

/// <summary>
/// Produces the <c>deleteId</c> for scheduled messages that do not specify one. Replace it to derive ids from
/// your own keys (a database id, for example) so you can cancel without storing the generated value.
/// </summary>
public interface IDeleteIdGenerator
{
    /// <summary>Returns a positive id.</summary>
    long NextId();
}
