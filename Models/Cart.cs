namespace ECommerceAnon.Models
{
    public class Cart
    {
        public int CartId { get; set; }
        public string SessionId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

        public decimal TotalAmount => CartItems.Sum(item => item.Quantity * item.Price);
        public int TotalItems => CartItems.Sum(item => item.Quantity);
    }
}
