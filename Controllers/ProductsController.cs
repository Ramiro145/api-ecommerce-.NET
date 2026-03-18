using ApiEcommerce.Models;
using ApiEcommerce.Models.Dtos;
using ApiEcommerce.Models.Dtos.Responses;
using ApiEcommerce.Repository.IRepository;
using Asp.Versioning;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiEcommerce.Controllers
{
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    [ApiVersionNeutral]
    [Authorize(Roles = "Admin")]
    public class ProductsController : ControllerBase
    {

        private readonly IProductRepository _productRepository;
        private readonly ICategoryRepository _categoryRepository;

        public ProductsController(IProductRepository productRepository, ICategoryRepository categoryRepository)
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
        }

        [AllowAnonymous]
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(List<ProductDto>), StatusCodes.Status200OK)]
        public IActionResult GetProducts()
        {
            var products = _productRepository.GetProducts();

            ICollection<ProductDto> productsDto = products.Adapt<List<ProductDto>>();
            
            return Ok(productsDto);

        }

        [AllowAnonymous]
        [HttpGet("{productId:int}", Name = "GetProduct")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]

        public IActionResult GetProduct(int productId) 
        {
            
            var product = _productRepository.GetProduct(productId);

            if (product == null) 
            {
                return NotFound($"No se encuentra producto con id: {productId}");
            }

            return Ok(product.Adapt<ProductDto>());
        
        }

        [AllowAnonymous]
        [HttpGet("paged", Name = "GetProductsInPage")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]

        public IActionResult GetProductsInPage([FromQuery] int pageNumber =1, [FromQuery] int pageSize =5)
        {
             if (pageNumber <1 || pageSize <1)
             {
             return BadRequest("Los parametros de paginacion no son validos");
             }
             var totalProducts = _productRepository.GetTotalProducts();

             var totalPages = (int) Math.Ceiling((double)totalProducts/pageSize);
             if (pageNumber > totalPages) 
             { 
             return NotFound("No hay mas paginas disponibles");
             }
             var products = _productRepository.GetProductsInPages(pageNumber, pageSize);
             var productDto = products.Adapt<List<ProductDto>>();
             var paginationResponse = new PaginationResponse<ProductDto>
             {
             PageNumber = pageNumber,
             PageSize = pageSize,
             TotalPages = totalPages,
             Items = productDto
             };
             return Ok(paginationResponse);

        }


        [HttpPost]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
        public IActionResult CreateProduct([FromForm] CreateProductDto createProductDto)
        {
            if (createProductDto == null)
            {
                return BadRequest(ModelState);
            }

            if (_productRepository.ProductExists(createProductDto.Name))
            {
                ModelState.AddModelError("CustomError", "El producto ya existe");
                return BadRequest(ModelState);
            }

            if (!_categoryRepository.CategoryExists(createProductDto.CategoryId))
            {
                ModelState.AddModelError("CustomError", $"La categoria con id: {createProductDto.CategoryId} no existe");
                return BadRequest(ModelState);
            }

            var product = createProductDto.Adapt<Product>();

            //anexo de img

            if (createProductDto.Image != null)
            {
                UploadProductImage(createProductDto, product);
            }
            else
            {
                //url a img por default
                product.ImgUrl = "https://placehold.co/300x300";
            }

            if (!_productRepository.CreateProduct(product))
            {
                ModelState.AddModelError("CustomError", $"Algo salio mal al guardar el registro {product.Name}");
                return StatusCode(500, ModelState);
            }

            var createdProduct = _productRepository.GetProduct(product.ProductId);

            var productToDto = createdProduct.Adapt<ProductDto>();

            return CreatedAtRoute("GetProduct", new { productId = product.ProductId }, productToDto);
        }

        private void UploadProductImage(dynamic productDto, Product product)
        {
            string fileName = product.ProductId + Guid.NewGuid().ToString() + Path.GetExtension(productDto.Image.FileName);
            var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "ProductsImages");
            if (!Directory.Exists(imagesFolder))
            {
                Directory.CreateDirectory(imagesFolder);
            }

            var filePath = Path.Combine(imagesFolder, fileName);
            FileInfo file = new FileInfo(filePath);
            if (file.Exists)
            {
                file.Delete();
            }

            using var fileStream = new FileStream(filePath, FileMode.Create);
            productDto.Image.CopyTo(fileStream);
            var baseUrl = $"{HttpContext.Request.Scheme}://{HttpContext.Request.Host.Value}{HttpContext.Request.PathBase.Value}";
            product.ImgUrl = $"{baseUrl}/ProductsImages/{fileName}";
            product.ImgUrlLocal = filePath;
        }

        [AllowAnonymous]
        [HttpGet("searchProductByCategory/{categoryId:int}", Name = "GetProductsForCategory")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(List<ProductDto>), StatusCodes.Status200OK)]
        public IActionResult GetProductsForCategory(int categoryId)
        {
            var products = _productRepository.GetProductsForCategory(categoryId);

            if (products.Count ==0) 
            {
                return NotFound($"Los productos con la categoria-id: {categoryId} no existen");
            }

            ICollection<ProductDto> productsDto = products.Adapt<List<ProductDto>>();

            return Ok(productsDto);

        }

        [AllowAnonymous]
        //no es necesario tipar por string en la ruta
        [HttpGet("searchProductByNameDescription/{searchTerm}", Name = "SearchProducts")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(List<ProductDto>), StatusCodes.Status200OK)]
        public IActionResult SearchProducts(string searchTerm)
        {
            var products = _productRepository.SearchProducts(searchTerm);

            if (products.Count ==0)
            {
                return NotFound($"Los productos con el nombre o descripcion: {searchTerm} no existen");
            }

            ICollection<ProductDto> productsDto = products.Adapt<List<ProductDto>>();

            return Ok(productsDto);

        }

        //no es necesario tipar por string en la ruta
        [HttpPatch("buyProduct/{name}/{quantity:int}", Name = "BuyProduct")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult BuyProduct(string name, int quantity)
        {
                
            if(string.IsNullOrWhiteSpace(name) || quantity <=0)
            {
                return BadRequest("Nombre de producto o cantidad no son validos");
            }

            var foundProduct = _productRepository.ProductExists(name);

            if (!foundProduct)
            {
                return NotFound($"El producto con ese nombre: {name}, no existe");
            }

            if(!_productRepository.BuyProduct(name, quantity))
            {
                ModelState.AddModelError("CustomError", $"No se pudo comprar el producto {name} o la cantidad es mayor al stock disponible");
                return BadRequest(ModelState);
            }

            var units = quantity ==1 ? "unidad" : "unidades";
            return Ok($"Se compro {quantity} {units} del producto: {name}");
          
        }

        //no es necesario tipar por string en la ruta
        [HttpPut("{productId:int}", Name = "UpdateProduct")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]

        public IActionResult UpdateProduct(int productId, [FromForm] UpdateProductDto updateProductDto)
        {
            if (updateProductDto == null)
            {
                return BadRequest(ModelState);
            }

            if (!_productRepository.ProductExists(productId))
            {
                ModelState.AddModelError("CustomError", "El producto no existe");
                return BadRequest(ModelState);
            }

            if (!_categoryRepository.CategoryExists(updateProductDto.CategoryId))
            {
                ModelState.AddModelError("CustomError", $"La categoria con id: {updateProductDto.CategoryId} no existe");
                return BadRequest(ModelState);
            }

            var product = updateProductDto.Adapt<Product>();

            product.ProductId = productId;

            //anexo de img

            if (updateProductDto.Image != null)
            {

                UploadProductImage(updateProductDto, product);

            }
            else
            {
                //url a img por default
                product.ImgUrl = "https://placehold.co/300x300";
            }

            if (!_productRepository.UpdateProduct(product))
            {
                ModelState.AddModelError("CustomError", $"Algo salio mal al actualizar el registro {product.Name}");
                return StatusCode(500, ModelState);
            }

            return NoContent();
        }


        [HttpDelete("{productId:int}", Name = "DeleteProduct")]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult DeleteProduct(int productId)
        {

            if (productId ==0)
            {
                return BadRequest(ModelState);
            }

            var product = _productRepository.GetProduct(productId);

            if (product == null)
            {
                ModelState.AddModelError("CustomError", $"El producto con id: {productId} no existe");
                return BadRequest(ModelState);
            }

            if (!_productRepository.DeleteProduct(product))
            {
                ModelState.AddModelError("CustomError", $"Algo salio mal al borrar el registro {product.Name}");
                return StatusCode(500, ModelState);
            }

            _productRepository.DeleteProduct(product);

            return NoContent();

        }
    }
}
