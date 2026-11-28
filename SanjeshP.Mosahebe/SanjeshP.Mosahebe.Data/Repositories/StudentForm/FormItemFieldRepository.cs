using Microsoft.EntityFrameworkCore;
using SanjeshP.Mosahebe.Common;
using SanjeshP.Mosahebe.Data.Contracts.StudentForm;
using SanjeshP.Mosahebe.Data.Repositories.Common;
using SanjeshP.Mosahebe.Entities.StudentForm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SanjeshP.Mosahebe.Data.Repositories.StudentForm
{
    public class FormItemFieldRepository : EntityFrameworkRepository<FormItemField>, IFormItemFieldRepository, IScopedDependency
    {
        public FormItemFieldRepository(ApplicationDbContext dbContext) : base(dbContext)
        {
        }

        public async Task<IEnumerable<FormItemField>> GetByFormItemIdAsync(int formItemId, CancellationToken cancellationToken)
        {
            return await TableNoTracking
                .Include(x => x.ExamFields)
                .Where(x => !x.IsDeleted && x.FormItemID == formItemId)
                .OrderBy(x => x.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task<IEnumerable<FormItemField>> GetByFormItemIdsAsync(IEnumerable<int> formItemIds, CancellationToken cancellationToken)
        {
            if (formItemIds == null || !formItemIds.Any()) return Array.Empty<FormItemField>();

            return await TableNoTracking
                .Include(x => x.ExamFields)
                .Where(x => !x.IsDeleted && formItemIds.Contains(x.FormItemID))
                .ToListAsync(cancellationToken);
        }

        public async Task<FormItemField?> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return await Table
                .Include(x => x.ExamFields)
                .Include(x => x.FormItems)
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        }

        public async Task AddFormItemFieldAsync(FormItemField entity, CancellationToken cancellationToken)
        {
            await AddAsync(entity, cancellationToken).ConfigureAwait(false);
        }

        public async Task AddFormItemFieldsAsync(IEnumerable<FormItemField> entities, CancellationToken cancellationToken)
        {
            await AddRangeAsync(entities, cancellationToken).ConfigureAwait(false);
        }

        public async Task UpdateFormItemFieldAsync(FormItemField entity, CancellationToken cancellationToken)
        {
            await UpdateAsync(entity, cancellationToken).ConfigureAwait(false);
        }

        public async Task DeleteFormItemFieldAsync(int id, CancellationToken cancellationToken)
        {
            var entity = await GetByIdAsync(id, cancellationToken);
            if (entity == null) throw new KeyNotFoundException("FormItemField not found.");
            await DeleteAsync(entity, cancellationToken).ConfigureAwait(false);
        }
        public async Task<int> DeleteFormItemFieldsAsync(int formItemId, IEnumerable<int> ids, CancellationToken cancellationToken)
        {
            var idList = ids?.Distinct().ToList() ?? new List<int>();
            if (idList.Count == 0) return 0;

            var entities = await Table
                .Where(x => !x.IsDeleted && x.FormItemID == formItemId && idList.Contains(x.Id))
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (entities.Count == 0)
                throw new KeyNotFoundException("FormItemField not found.");

            await DeleteRangeAsync(entities, cancellationToken).ConfigureAwait(false);
            return entities.Count;
        }
        public async Task<IEnumerable<int>> GetExamFieldIdsByFormItemIdAsync(int formItemId, CancellationToken cancellationToken)
        {
            return await TableNoTracking
                .Where(x => !x.IsDeleted && x.FormItemID == formItemId)
                .Select(x => x.ExamFieldID)
                .ToListAsync(cancellationToken);
        }

        public async Task<IEnumerable<int>> GetFormItemIdsByExamFieldIdAsync(int examFieldId, CancellationToken cancellationToken)
        {
            return await TableNoTracking
                .Where(x => !x.IsDeleted && x.ExamFieldID == examFieldId)
                .Select(x => x.FormItemID)
                .ToListAsync(cancellationToken);
        }
    }
}