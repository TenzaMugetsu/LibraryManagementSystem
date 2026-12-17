using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace BookStore;
public class Book {
 [ConcurrencyCheck,MaxLength(16)] public byte[] Version {get;set;}=[];
 public int Id {get;set;}
 [MaxLength(240)] public string Title {get;set;}="";
 [MaxLength(160)] public string Publisher {get;set;}="";
 [MaxLength(80)] public string Genre {get;set;}="";
 public int Year {get;set;} public int Pages {get;set;}
 [MaxLength(24)] public string? Isbn {get;set;}
 public List<BookAuthor> Credits {get;set;}=[];
 public List<Copy> Copies {get;set;}=[];
 public Asset? Asset {get;set;}
}
public class Author {public int Id {get;set;} [MaxLength(160)] public string Name {get;set;}="";}
public class BookAuthor {public int BookId {get;set;} public Book Book {get;set;}=null!;
 public int AuthorId {get;set;} public Author Author {get;set;}=null!;}
public enum Status {Available,Issued,Lost,Retired}
public class Copy {public int Id {get;set;} public int BookId {get;set;} public Book Book {get;set;}=null!;
 [MaxLength(48)] public string Inventory {get;set;}=""; public Status State {get;set;}
 [ConcurrencyCheck,MaxLength(16)] public byte[] Version {get;set;}=[];}
public class Patron {public int Id {get;set;} [MaxLength(48)] public string Card {get;set;}="";}
public class Loan {public int Id {get;set;} public int CopyId {get;set;} public Copy Copy {get;set;}=null!;
 public int PatronId {get;set;} public Patron Patron {get;set;}=null!;
 public DateTime IssuedUtc {get;set;} public DateTime? ReturnedUtc {get;set;}}
public class Asset { [Key] public int BookId {get;set;} public Book Book {get;set;}=null!;
 public byte[] Content {get;set;}=[]; [MaxLength(32)] public byte[] Digest {get;set;}=[];}
public class Audit {public int Id {get;set;} public DateTime AtUtc {get;set;}=DateTime.UtcNow;
 [MaxLength(450)] public string Actor {get;set;}=""; [MaxLength(320)] public string Event {get;set;}="";}
public class StoreContext:IdentityDbContext<IdentityUser>{
 public StoreContext(DbContextOptions<StoreContext> options):base(options){
  Database.AutoTransactionBehavior=AutoTransactionBehavior.Always;
 }
 public DbSet<Book> Books=>Set<Book>(); public DbSet<Copy> Copies=>Set<Copy>(); public DbSet<Patron> Patrons=>Set<Patron>();
 public DbSet<Loan> Loans=>Set<Loan>(); public DbSet<Author> Authors=>Set<Author>(); public DbSet<Asset> Assets=>Set<Asset>();
 public DbSet<Audit> Events=>Set<Audit>();
 protected override void OnModelCreating(ModelBuilder b){base.OnModelCreating(b);
 b.Entity<BookAuthor>().ToTable("BookAuthors").HasKey(x=>new{x.BookId,x.AuthorId});
 b.Entity<Book>().HasIndex(x=>x.Isbn).IsUnique();
 b.Entity<Copy>().HasIndex(x=>x.Inventory).IsUnique(); b.Entity<Patron>().HasIndex(x=>x.Card).IsUnique();
 b.Entity<Loan>().Property<int?>("OpenCopyId").HasComputedColumnSql("CASE WHEN `ReturnedUtc` IS NULL THEN `CopyId` ELSE NULL END", stored:false);
 b.Entity<Loan>().HasIndex("OpenCopyId").IsUnique();
 b.Entity<Asset>().Property(x=>x.Content).HasColumnType("longblob");
 b.Entity<Asset>().Property(x=>x.Digest).HasColumnType("binary(32)");
 b.Entity<Book>().Property(x=>x.Version).HasColumnType("binary(16)");
 b.Entity<Loan>().ToTable(t=>t.HasCheckConstraint("CK_Loan_Time","`ReturnedUtc` IS NULL OR `ReturnedUtc` >= `IssuedUtc`"));
 b.Entity<Copy>().ToTable(t=>t.HasCheckConstraint("CK_Copy_State","`State` BETWEEN 0 AND 3"));
 b.Entity<Copy>().Property(x=>x.Version).HasColumnType("binary(16)");
 }
 private void Stamp(){
  foreach(var e in ChangeTracker.Entries().Where(e=>e.Entity is Book or Copy && e.State is EntityState.Added or EntityState.Modified))
   e.Property("Version").CurrentValue=Guid.NewGuid().ToByteArray();
 }
 public override int SaveChanges(bool accept){Stamp();return base.SaveChanges(accept);}
 public override Task<int> SaveChangesAsync(bool accept,CancellationToken token=default){Stamp();return base.SaveChangesAsync(accept,token);}
}
