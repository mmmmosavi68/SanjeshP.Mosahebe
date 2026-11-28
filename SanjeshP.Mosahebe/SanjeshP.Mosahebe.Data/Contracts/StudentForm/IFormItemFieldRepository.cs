using SanjeshP.Mosahebe.Data.Contracts.Common;
using SanjeshP.Mosahebe.Entities.StudentForm;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SanjeshP.Mosahebe.Data.Contracts.StudentForm
{
    public interface IFormItemFieldRepository : IEntityFrameworkRepository<FormItemField>
    {
        Task<IEnumerable<FormItemField>> GetByFormItemIdAsync(int formItemId, CancellationToken cancellationToken);
        Task<IEnumerable<FormItemField>> GetByFormItemIdsAsync(IEnumerable<int> formItemIds, CancellationToken cancellationToken);
        Task<FormItemField?> GetByIdAsync(int id, CancellationToken cancellationToken);
        Task AddFormItemFieldAsync(FormItemField entity, CancellationToken cancellationToken);
        Task AddFormItemFieldsAsync(IEnumerable<FormItemField> entities, CancellationToken cancellationToken);
        Task UpdateFormItemFieldAsync(FormItemField entity, CancellationToken cancellationToken);
        Task DeleteFormItemFieldAsync(int id, CancellationToken cancellationToken);
        Task<int> DeleteFormItemFieldsAsync(int formItemId, IEnumerable<int> ids, CancellationToken cancellationToken);
        Task<IEnumerable<int>> GetExamFieldIdsByFormItemIdAsync(int formItemId, CancellationToken cancellationToken);
        Task<IEnumerable<int>> GetFormItemIdsByExamFieldIdAsync(int examFieldId, CancellationToken cancellationToken);

    }
}