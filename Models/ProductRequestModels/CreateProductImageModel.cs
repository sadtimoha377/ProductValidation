using FluentValidation;
using Microsoft.EntityFrameworkCore;
using p48_lessons_asp.Data;

namespace p48_lessons_asp.Models.ProductRequestModels;

public class CreateProductImageRequest
{
    public Guid ProductId { get; set; }
    public IFormFile? Image { get; set; }
}

public class CreateProductImageValidator : AbstractValidator<CreateProductImageRequest>
{
    private readonly DataContext _dataContext;
    private readonly string[] _allowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MAX_FILE_SIZE = 5 * 1024 * 1024;

    public CreateProductImageValidator(DataContext dataContext)
    {
        _dataContext = dataContext;

        RuleFor(x => x.ProductId).Cascade(CascadeMode.Stop)
        .NotEmpty().WithMessage("ProductId is required")
        .MustAsync(async (productId, token) =>
        {
            return await _dataContext.Products.AnyAsync(p => p.Id == productId && p.DeletedAt == null, token);
        }).WithMessage("Product not found");

        RuleFor(x => x.Image).NotNull().WithMessage("Image is required");

        RuleFor(x => x.Image!.Length)
        .GreaterThan(0).WithMessage("Image file is empty")
        .LessThanOrEqualTo(MAX_FILE_SIZE).WithMessage("Image size must be less than or equal 5MB")
        .When(x => x.Image != null);

        RuleFor(x => x.Image!.FileName)
        .Must(fileName => _allowedExtensions.Contains(Path.GetExtension(fileName).ToLowerInvariant()))
        .WithMessage("Image must be .jpg, .jpeg, .png or .webp")
        .When(x => x.Image != null);

        RuleFor(x => x.Image!.ContentType)
        .Must(contentType => contentType.StartsWith("image/"))
        .WithMessage("File must be an image")
        .When(x => x.Image != null);
    }
}
