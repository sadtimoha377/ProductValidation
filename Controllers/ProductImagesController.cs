using AutoMapper;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using p48_lessons_asp.Data;
using p48_lessons_asp.Data.Entity;
using p48_lessons_asp.DTO.Product;
using p48_lessons_asp.Models;
using p48_lessons_asp.Models.ProductRequestModels;
using p48_lessons_asp.Services.FluentValidation;

namespace p48_lessons_asp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductImagesController : ControllerBase
    {
        private readonly DataContext _dataContext;
        private readonly IValidator<CreateProductImageRequest> _validator;
        private readonly IMapper _mapper;
        private readonly IWebHostEnvironment _environment;

        public ProductImagesController(DataContext dataContext, IValidator<CreateProductImageRequest> validator, IMapper mapper, IWebHostEnvironment environment)
        {
            _dataContext = dataContext;
            _validator = validator;
            _mapper = mapper;
            _environment = environment;
        }

        [HttpPost]
        public async Task<IActionResult> CreateProductImage([FromForm] CreateProductImageRequest model)
        {
            var validationResult = await _validator.GetErrorsAsync(model);
            if (validationResult != null)
            {
                return new ObjectResult(
                    new ResponseModel<List<object>>
                    {
                        StatusCode = StatusCodes.Status400BadRequest,
                        Message = "Validation failed",
                        Data = validationResult
                    })
                {
                    StatusCode = StatusCodes.Status400BadRequest
                };
            }

            var image = model.Image!;
            var fileName = $"{Guid.NewGuid()}{Path.GetExtension(image.FileName).ToLowerInvariant()}";
            var folder = Path.Combine(_environment.WebRootPath, "images", "products", model.ProductId.ToString());
            Directory.CreateDirectory(folder);
            using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
            {
                await image.CopyToAsync(stream);
            }

            var productImage = new ProductImage
            {
                ProductId = model.ProductId,
                Url = $"/images/products/{model.ProductId}/{fileName}",
                Order = _dataContext.ProductImages.Count(i => i.ProductId == model.ProductId)
            };
            try
            {
                await _dataContext.ProductImages.AddAsync(productImage);
                await _dataContext.SaveChangesAsync();
                return new ObjectResult(
                    new ResponseModel<ProductImageDto>
                    {
                        StatusCode = StatusCodes.Status201Created,
                        Message = "Product image successfuly created",
                        Data = _mapper.Map<ProductImageDto>(productImage)
                    })
                {
                    StatusCode = StatusCodes.Status201Created
                };
            }
            catch (OperationCanceledException)
            {
                return new ObjectResult(
                    new ResponseModel<object>
                    {
                        StatusCode = StatusCodes.Status503ServiceUnavailable,
                        Message = "Service unavailable"
                    })
                {
                    StatusCode = StatusCodes.Status503ServiceUnavailable
                };
            }
        }
    }
}
