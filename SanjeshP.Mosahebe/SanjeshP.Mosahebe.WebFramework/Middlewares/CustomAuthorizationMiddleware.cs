using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using SanjeshP.Mosahebe.Common;
using SanjeshP.Mosahebe.Data.Contracts.Menus;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace SanjeshP.Mosahebe.WebFramework.Middlewares
{
    public class CustomAuthorizationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IMemoryCache _memoryCache;

        public CustomAuthorizationMiddleware(RequestDelegate next, IMemoryCache memoryCache)
        {
            _next = next;
            _memoryCache = memoryCache;
        }

        public async Task InvokeAsync(HttpContext context, IViewUserMenubarRepository viewUserMenubarRepository, ILogger<CustomAuthorizationMiddleware> logger)
        {
            var endpoint = context.GetEndpoint();

            // ۱. اگر متد یا کنترلر با [AllowAnonymous] علامت‌گذاری شده، عبور بده
            if (endpoint?.Metadata?.GetMetadata<IAllowAnonymous>() != null)
            {
                await _next(context);
                return;
            }

            // ۲. تشخیص area از Route data
            var area = context.GetRouteValue("area")?.ToString();

            if (string.Equals(area, "Student", StringComparison.OrdinalIgnoreCase))
            {
                // ۳. برای دانشجو از StudentScheme احراز هویت کن
                var studentAuth = await context.AuthenticateAsync("StudentScheme");
                if (!studentAuth.Succeeded)
                {
                    await context.SignOutAsync("StudentScheme");
                    context.Response.Redirect("/Student/StudentLogin/Login");
                    return;
                }

                // ۴. مجوز ساده: نقش باید Student باشد
                if (!context.User.IsInRole("Student"))
                {
                    await context.SignOutAsync("StudentScheme");
                    context.Response.Redirect("/Student/StudentLogin/Login");
                    return;
                }

                await _next(context);
                return;
            }

            // ۵. برای کاربران عادی از UserScheme احراز هویت کن
            var userAuth = await context.AuthenticateAsync("UserScheme");
            if (!userAuth.Succeeded)
            {
                await context.ChallengeAsync("UserScheme");
                return;
            }

            // ۶. توکن کاربر
            var token = context.User.FindFirst("Token")?.Value;
            if (string.IsNullOrEmpty(token))
            {
                await context.SignOutAsync("UserScheme");
                context.Response.Redirect("/Login");
                return;
            }

            // ۷. شناسه کاربر برای بازسازی دسترسی‌ها از دیتابیس
            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId))
            {
                await context.SignOutAsync("UserScheme");
                context.Response.Redirect("/Login");
                return;
            }

            // ۸. دسترسی‌ها از MemoryCache؛ اگر کش نبود (ری‌استارت برنامه یا انقضای ۳۰ دقیقه‌ای) از دیتابیس بازسازی می‌شود
            var cacheKey = $"UserPermissions_{token}";
            if (!_memoryCache.TryGetValue(cacheKey, out List<UserAccessViewModel> permissions))
            {
                var fullName = context.User.FindFirst(ClaimTypes.Name)?.Value ?? string.Empty;
                var nameParts = fullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                var firstName = nameParts.Length > 0 ? nameParts[0] : string.Empty;
                var lastName = nameParts.Length > 1 ? nameParts[1] : string.Empty;
                var roleNameFa = context.User.FindFirst("RoleNameFa")?.Value ?? string.Empty;

                permissions = viewUserMenubarRepository.GetUserAccessMenus(userId, context.RequestAborted)
                    .Select(x => new UserAccessViewModel
                    {
                        MenuTitle = x.MenuTitle ?? "Default Title",
                        PageCode = x.PageCode ?? 0,
                        SowMenu = x.ShowMenu ?? false,
                        CssClass = x.CssClass ?? "default-class",
                        Icon = x.Icon ?? "default-icon",
                        Area = x.Area ?? "default-area",
                        ControllerName = x.ControllerName ?? "default-controller",
                        ActionName = x.ActionName ?? "default-action",
                        Person_Checkecd = x.Person_Checkecd,
                        Group_Checkecd = x.Group_Checkecd,
                        Disabled = x.disabled,
                        IsParent = x.IsParent,
                        FirstName = firstName,
                        LastName = lastName,
                        RoleNameFa = roleNameFa
                    }).ToList();

                _memoryCache.Set(cacheKey, permissions, TimeSpan.FromMinutes(30));
            }

            var areaName = context.GetRouteValue("area")?.ToString();
            var controller = context.GetRouteValue("controller")?.ToString();
            var action = context.GetRouteValue("action")?.ToString();

            var hasAccess = permissions.Any(m =>
                m.Area == areaName &&
                m.ControllerName == controller &&
                m.ActionName == action &&
                (m.Person_Checkecd || m.Group_Checkecd));

            if (!hasAccess)
            {
                logger.LogWarning("Access denied: user {UserId}, {Area}/{Controller}/{Action}", userId, areaName, controller, action);

                // AJAX ⇒ 403، وگرنه صفحه‌ی AccessDenied
                if (context.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    context.Response.Clear();
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsync("شما مجوز دسترسی به این بخش را ندارید.");
                }
                else
                {
                    context.Response.Redirect("/SharedError/AccessDenied");
                }
                return;
            }

            await _next(context);
        }
    }
}