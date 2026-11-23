namespace Taqnyat.AspNetCore.Common.Validation;

/// <summary>Business rules for one request type. Returns problems; never throws and never touches the network.</summary>
internal interface IRequestValidator<in TRequest>
{
    ValidationErrors Validate(TRequest request);
}
