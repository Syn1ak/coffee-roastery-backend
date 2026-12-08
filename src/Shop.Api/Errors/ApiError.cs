namespace Shop.Api.Errors;

// The body of every error response the API sends.
// Title: the kind of error, the same every time it happens.
// Detail: what happened this time.
// Code: a stable value for client code to branch on, instead of parsing Title or Detail.
record ApiError(string Title, string Detail, string Code);
