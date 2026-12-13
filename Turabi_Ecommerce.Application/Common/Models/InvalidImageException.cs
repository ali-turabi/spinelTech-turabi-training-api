namespace Turabi_Ecommerce.Application.Common.Models;

public sealed class InvalidImageException(string message) : Exception(message);
