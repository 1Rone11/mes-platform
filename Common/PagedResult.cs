namespace MesApi.Common;

/// <summary>
/// 分页结构。前端 P3 的分页组件直接按 Total/Page/PageSize 渲染，
/// 不要每个接口各写一套 items/total/current 的字段名。
/// </summary>
public record PagedResult<T>(int Total, int Page, int PageSize, List<T> Items)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}
