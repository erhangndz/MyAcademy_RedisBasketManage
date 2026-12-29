using Microsoft.AspNetCore.Identity;
using Newtonsoft.Json;
using RedisBasketApp.Web.DTOs.Baskets;
using RedisBasketApp.Web.Entities;
using RedisBasketApp.Web.Services.Products;
using RedisBasketApp.Web.Settings;
using StackExchange.Redis;
using System.Threading.Tasks;

namespace RedisBasketApp.Web.Services.Baskets
{
    public class BasketService(RedisService _redisService,
                               IHttpContextAccessor _httpContextAccessor,
                               UserManager<AppUser> _userManager,
                               IProductService _productService) : IBasketService
    {

        private async Task<string> GetUserId()
        {
            var userName = _httpContextAccessor.HttpContext.User.Identity.Name;
            var user = await _userManager.FindByNameAsync(userName);
            return user.Id;
        }


        public async Task AddBasketItemAsync(string productId)
        {
            var basket = await GetBasketAsync();

            var product = await _productService.GetByIdAsync(productId);

            if (!basket.BasketItems.Any(x => x.ProductId == productId))
            {
                basket.BasketItems.Add(new BasketItemDto
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ImageUrl = product.ImageUrl,
                    Price = product.Price,
                    Quantity = 1
                });
            }

            var item = basket.BasketItems.FirstOrDefault(x => x.ProductId == productId);
            item.Quantity += 1;

            await SaveBasketAsync(basket);
        }

        public async Task DeleteBasketAsync()
        {
            var userId = await GetUserId();
            await _redisService.GetDb().KeyDeleteAsync(userId);
        }

        public async Task<BasketTotalDto> GetBasketAsync()
        {
            var userId = await GetUserId();
            var basket = await _redisService.GetDb().StringGetAsync(userId);

            if (basket.IsNull)
            {
                new BasketTotalDto
                {
                    UserId = userId,
                    BasketItems = new List<BasketItemDto>()
                };
            }

            return JsonConvert.DeserializeObject<BasketTotalDto>(basket);
        }

        public async Task RemoveBasketItemAsync(string productId)
        {
            var basket = await GetBasketAsync();
            var deleteItem = basket.BasketItems.FirstOrDefault(x => x.ProductId == productId);
            basket.BasketItems.Remove(deleteItem);
            await SaveBasketAsync(basket);
        }

        public async Task DecreaseBasketItemAsync(string productId)
        {
            var basket = await GetBasketAsync();
            var deleteItem = basket.BasketItems.FirstOrDefault(x => x.ProductId == productId);
            if(deleteItem.Quantity == 1)
            {
                await RemoveBasketItemAsync(deleteItem.ProductId);
            }
            deleteItem.Quantity -= 1;
            await SaveBasketAsync(basket);
            
        }


        public async Task SaveBasketAsync(BasketTotalDto basketTotalDto)
        {

            var userId = await GetUserId();
            var basket = JsonConvert.SerializeObject(basketTotalDto);
            await _redisService.GetDb().StringSetAsync(userId, basket);
        }
    }
}
