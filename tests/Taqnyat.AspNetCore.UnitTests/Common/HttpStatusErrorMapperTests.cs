using System.Net;

using Taqnyat.AspNetCore.Common.Http;
using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.UnitTests.Common;

public class HttpStatusErrorMapperTests
{
    [Theory]
    [InlineData(HttpStatusCode.BadRequest, TaqnyatErrorKind.Validation, false)]
    [InlineData(HttpStatusCode.Unauthorized, TaqnyatErrorKind.Authentication, false)]
    [InlineData(HttpStatusCode.Forbidden, TaqnyatErrorKind.Authentication, false)]
    [InlineData(HttpStatusCode.NotFound, TaqnyatErrorKind.NotFound, false)]
    [InlineData(HttpStatusCode.MethodNotAllowed, TaqnyatErrorKind.MethodNotAllowed, false)]
    [InlineData(HttpStatusCode.RequestTimeout, TaqnyatErrorKind.Timeout, true)]
    [InlineData(HttpStatusCode.UnprocessableEntity, TaqnyatErrorKind.Validation, false)]
    [InlineData(HttpStatusCode.TooManyRequests, TaqnyatErrorKind.RateLimited, true)]
    [InlineData(HttpStatusCode.InternalServerError, TaqnyatErrorKind.ServiceUnavailable, true)]
    [InlineData(HttpStatusCode.BadGateway, TaqnyatErrorKind.ServiceUnavailable, true)]
    [InlineData(HttpStatusCode.ServiceUnavailable, TaqnyatErrorKind.ServiceUnavailable, true)]
    [InlineData(HttpStatusCode.GatewayTimeout, TaqnyatErrorKind.ServiceUnavailable, true)]
    [InlineData(HttpStatusCode.Conflict, TaqnyatErrorKind.Unknown, false)]
    public void Maps_status_to_kind_and_transience(HttpStatusCode status, TaqnyatErrorKind kind, bool transient)
    {
        var error = HttpStatusErrorMapper.Map(status, vendorMessage: null);

        error.Kind.ShouldBe(kind);
        error.IsTransient.ShouldBe(transient);
        error.HttpStatusCode.ShouldBe((int)status);
        error.Message.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Prefers_the_vendor_message() =>
        HttpStatusErrorMapper.Map(HttpStatusCode.Unauthorized, "invalid credentials information")
            .Message.ShouldBe("invalid credentials information");
}
