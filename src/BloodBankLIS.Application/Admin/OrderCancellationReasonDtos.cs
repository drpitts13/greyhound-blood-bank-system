using BloodBankLIS.Domain.Entities.Configuration;

namespace BloodBankLIS.Application.Admin;

public sealed record OrderCancellationReasonDto(
    long Id,
    string Code,
    string Text,
    int SortOrder,
    bool IsActive,
    bool RequiresComment = false)
{
    public static OrderCancellationReasonDto From(OrderCancellationReason entity) =>
        new(entity.Id, entity.Code, entity.Text, entity.SortOrder, entity.IsActive, entity.RequiresComment);
}

public sealed record SaveOrderCancellationReasonRequest(string Code, string Text, int SortOrder, bool RequiresComment = false);

public sealed record OrderCancellationReasonRefDto(string Code, string Text, int SortOrder, bool RequiresComment = false);
