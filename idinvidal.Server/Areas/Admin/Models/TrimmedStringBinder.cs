using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;

namespace idinvidal.Server.Areas.Admin.Models;

/// <summary>後台表單的文字一律去除前後空白，密碼除外。在驗證之前處理，因此貼上時多出的空白不會被誤判為格式錯誤。</summary>
public class TrimmedStringBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var metadata = context.Metadata;
        return metadata.ModelType == typeof(string)
            && metadata.ContainerType?.Namespace == typeof(ContentForm).Namespace
            && metadata.DataTypeName != nameof(DataType.Password)
                ? new TrimmedStringBinder(new SimpleTypeModelBinder(
                    typeof(string), context.Services.GetRequiredService<ILoggerFactory>()))
                : null;
    }

    private sealed class TrimmedStringBinder(IModelBinder inner) : IModelBinder
    {
        public async Task BindModelAsync(ModelBindingContext context)
        {
            await inner.BindModelAsync(context);
            if (context.Result is { IsModelSet: true, Model: string text })
            {
                context.Result = ModelBindingResult.Success(text.Trim());
            }
        }
    }
}
