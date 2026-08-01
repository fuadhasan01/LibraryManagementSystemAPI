using System;
using System.Collections.Generic;
using System.Linq;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Library.Tests.Helpers;

public class TestFixture : IDisposable
{
    public ApplicationDbContext Context { get; }

    public TestFixture()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        Context = new ApplicationDbContext(options);
        SeedData();
    }

    private void SeedData()
    {
        // Seed test data
        var user = TestDataHelper.CreateTestUser("admin@test.com", UserRole.Admin);
        Context.Users.Add(user);

        var memberUser = TestDataHelper.CreateTestUser("member@test.com", UserRole.Member);
        Context.Users.Add(memberUser);

        var member = TestDataHelper.CreateTestMember(memberUser);
        Context.Members.Add(member);

        var book = TestDataHelper.CreateTestBook("Test Book 1", 5);
        Context.Books.Add(book);

        var branch = TestDataHelper.CreateTestBranch();
        Context.Branches.Add(branch);

        Context.SaveChanges();
    }

    public void Dispose()
    {
        Context.Database.EnsureDeleted();
        Context.Dispose();
        GC.SuppressFinalize(this);
    }
}