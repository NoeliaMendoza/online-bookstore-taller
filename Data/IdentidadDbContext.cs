using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace OnlineBookstore.Data;

public sealed class IdentidadDbContext(DbContextOptions<IdentidadDbContext> options)
    : IdentityDbContext<IdentityUser>(options);
