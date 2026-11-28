using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SanjeshP.Mosahebe.Data.Contracts.Exam;
using SanjeshP.Mosahebe.Data.Contracts.StudentForm;
using SanjeshP.Mosahebe.Entities.StudentForm;
using SanjeshP.Mosahebe.Presentation.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SanjeshP.Mosahebe.Presentation.Controllers
{
    [Area("StudentForm")]
    public class FormItemFieldController : Controller
    {
        private readonly IFormItemFieldRepository _formItemFieldRepository;
        private readonly IExamFieldRepository _examFieldRepository;
        private readonly IFormItemRepository _formItemRepository;
        private readonly ILogger<FormItemFieldController> _logger;

        public FormItemFieldController(IFormItemFieldRepository formItemFieldRepository, IExamFieldRepository examFieldRepository, IFormItemRepository formItemRepository, ILogger<FormItemFieldController> logger)
        {
            _formItemFieldRepository = formItemFieldRepository;
            _examFieldRepository = examFieldRepository;
            _formItemRepository = formItemRepository;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index(int formItemId)
        {
            ViewData["FormItemId"] = formItemId;
            return PartialView();
        }

        [HttpGet]
        public async Task<IActionResult> FormItemFieldList(int formItemId, CancellationToken cancellationToken)
        {
            try
            {
                var fields = await _formItemFieldRepository.GetByFormItemIdAsync(formItemId, cancellationToken);

                var model = fields.Select(x => new FormItemFieldViewModel
                {
                    Id = x.Id,
                    FormItemId = x.FormItemID,
                    ExamFieldId = x.ExamFieldID,
                    ExamFieldTitle = x.ExamFields?.Title ?? "نامشخص",
                    StandardCode = x.ExamFields?.StandardCode
                }).OrderBy(f => f.ExamFieldTitle).ToList();

                var formItem = await _formItemRepository.GetByFormItemIdAsync(formItemId, cancellationToken);
                ViewData["FormItemTitle"] = formItem?.Title;
                ViewData["FormItemId"] = formItemId;

                return PartialView("FormItemFieldList", model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading FormItemFieldList for formItemId {FormItemId}", formItemId);
                return StatusCode(500, "خطا در بارگزاری رشته‌های فرم");
            }
        }

        [HttpGet]
        public async Task<IActionResult> FieldsNotAssignedToFormItem(int formItemId, CancellationToken cancellationToken)
        {
            try
            {
                var allFields = await _examFieldRepository.GetAllFieldsByExamIdAsync(cancellationToken);
                var existing = await _formItemFieldRepository.GetByFormItemIdAsync(formItemId, cancellationToken);

                var notAssigned = allFields
                    .Where(f => !existing.Any(e => e.ExamFieldID == f.Id))
                    .Select(f => new FormItemFieldViewModel
                    {
                        Id = f.Id,
                        ExamFieldTitle = f.Title,
                        StandardCode = f.StandardCode
                    })
                    .ToList();

                ViewData["FormItemId"] = formItemId;
                return PartialView("FieldsNotAssignedToFormItem", notAssigned);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading FieldsNotAssignedToFormItem for formItemId {FormItemId}", formItemId);
                return StatusCode(500, "خطا در بارگزاری رشته‌های موجود");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddFieldToFormItem(int formItemId, int fieldId, CancellationToken cancellationToken)
        {
            if (formItemId <= 0 || fieldId <= 0)
                return BadRequest(new { success = false, message = "پارامترهای ورودی نامعتبر هستند." });

            try
            {
                var exists = await _formItemFieldRepository.TableNoTracking
                    .AnyAsync(x => x.FormItemID == formItemId && x.ExamFieldID == fieldId && !x.IsDeleted, cancellationToken);

                if (exists)
                    return BadRequest(new { success = false, message = "رشته قبلاً به این آیتم فرم تخصیص داده شده است." });

                var entity = new FormItemField
                {
                    FormItemID = formItemId,
                    ExamFieldID = fieldId
                };

                await _formItemFieldRepository.AddFormItemFieldAsync(entity, cancellationToken);
                return Ok(new { success = true, message = "رشته با موفقیت به آیتم فرم اضافه شد." });
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogError(dbEx, "DB error adding field {FieldId} to formItem {FormItemId}", fieldId, formItemId);
                return StatusCode(500, new { success = false, message = "خطا در ثبت اطلاعات در پایگاه داده." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding field {FieldId} to formItem {FormItemId}", fieldId, formItemId);
                return StatusCode(500, new { success = false, message = "خطای سرور" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddFieldsToFormItem(int formItemId, int[] fieldIds, CancellationToken cancellationToken)
        {
            if (formItemId <= 0 || fieldIds == null || fieldIds.Length == 0)
                return BadRequest(new { success = false, message = "هیچ رشته‌ای انتخاب نشده است." });

            try
            {
                var allFields = await _examFieldRepository.GetAllFieldsByExamIdAsync(cancellationToken);
                var validIds = allFields.Select(f => f.Id).ToHashSet();
                var existingIds = (await _formItemFieldRepository.GetExamFieldIdsByFormItemIdAsync(formItemId, cancellationToken)).ToHashSet();

                var newIds = fieldIds
                    .Distinct()
                    .Where(id => validIds.Contains(id) && !existingIds.Contains(id))
                    .ToList();

                if (newIds.Count == 0)
                    return BadRequest(new { success = false, message = "رشته‌های انتخابی قبلاً به این آیتم فرم تخصیص داده شده‌اند." });

                var entities = newIds.Select(id => new FormItemField
                {
                    FormItemID = formItemId,
                    ExamFieldID = id
                }).ToList();

                await _formItemFieldRepository.AddFormItemFieldsAsync(entities, cancellationToken);
                return Ok(new { success = true, count = newIds.Count, message = newIds.Count + " رشته با موفقیت به آیتم فرم اضافه شد." });
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogError(dbEx, "DB error adding fields to formItem {FormItemId}", formItemId);
                return StatusCode(500, new { success = false, message = "خطا در ثبت اطلاعات در پایگاه داده." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding fields to formItem {FormItemId}", formItemId);
                return StatusCode(500, new { success = false, message = "خطای سرور" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFieldFromFormItem(int id, CancellationToken cancellationToken)
        {
            if (id <= 0) return BadRequest(new { success = false, message = "شناسه نامعتبر است." });

            try
            {
                await _formItemFieldRepository.DeleteFormItemFieldAsync(id, cancellationToken);
                return Ok(new { success = true, message = "رشته با موفقیت حذف شد." });
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { success = false, message = "رشته‌ای برای حذف یافت نشد." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing FormItemField id {Id}", id);
                return StatusCode(500, new { success = false, message = "خطای سرور" });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFieldsFromFormItem(int formItemId, int[] ids, CancellationToken cancellationToken)
        {
            if (formItemId <= 0 || ids == null || ids.Length == 0)
                return BadRequest(new { success = false, message = "هیچ رشته‌ای انتخاب نشده است." });

            try
            {
                var count = await _formItemFieldRepository.DeleteFormItemFieldsAsync(formItemId, ids, cancellationToken);
                return Ok(new { success = true, count = count, message = count + " رشته با موفقیت حذف شد." });
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { success = false, message = "رشته‌ای برای حذف یافت نشد." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error removing fields from formItem {FormItemId}", formItemId);
                return StatusCode(500, new { success = false, message = "خطای سرور" });
            }
        }
    }
}