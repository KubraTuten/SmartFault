namespace SmartFault.Api.Enums;

// DB'de metin olarak saklanır; dönüşüm atlanırsa EF sütunu int sanıp hata verir.
public enum Role { Customer, Operations, Field }
