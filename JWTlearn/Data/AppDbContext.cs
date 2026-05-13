using Microsoft.EntityFrameworkCore;
using JWTlearn.Entities;

namespace JWTlearn.Data
{
    public class AppDbContext : DbContext
    // inherit from DbContext — gets all database tools
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        // receives configuration (connection string etc)
        // passes it to the parent DbContext
        public DbSet<User> Users { get; set; }
        // DbSet<User> = the Users table in the database
        // you use this to query and save users
        // EF Core creates the actual table from your User entity
    }
}
