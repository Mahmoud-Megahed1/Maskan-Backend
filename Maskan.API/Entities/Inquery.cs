namespace Maskan.API.Entities;

public class Inquery
{
	public int InqueryId { get; set; }

	public int PropertyId { get; set; }
	public Property Property { get; set; } = null!; 

	public string BuyerId { get; set; } = string.Empty; 
	public ApplicationUser Buyer { get; set; } = null!;

	public string Status { get; set; } = "Pending"; // Pending , Confirmed , Rejected 

	public DateTime PreferredVisitData { get; set; } 
	public string? Note { get; set;  } 
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;


}
