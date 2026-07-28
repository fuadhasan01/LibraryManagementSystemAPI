using AutoMapper;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Books;
using Library.Application.DTOs.Borrow;
using Library.Application.DTOs.Branches;
using Library.Application.DTOs.Members;
using Library.Application.DTOs.Reservation;
using Library.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Library.Application.Mappings
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // User mappings
            CreateMap<User, UserDto>();

            // Book mappings
            CreateMap<Book, BookDto>();
            CreateMap<CreateBookRequest, Book>();
            CreateMap<UpdateBookRequest, Book>()
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

            // Add these mappings For Member
            CreateMap<Member, MemberDto>();
            CreateMap<CreateMemberRequest, User>();
            CreateMap<CreateMemberRequest, Member>()
                .ForMember(dest => dest.MembershipDate, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.MembershipExpiryDate, opt => opt.MapFrom(src => DateTime.UtcNow.AddYears(1)))
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => true))
                .ForMember(dest => dest.OutstandingFines, opt => opt.MapFrom(src => 0))
                .ForMember(dest => dest.CurrentBorrowedCount, opt => opt.MapFrom(src => 0));
            CreateMap<UpdateMemberRequest, Member>();

            // Add these mappings For BorrowTransaction
            CreateMap<BorrowTransaction, BorrowTransactionDto>();
            CreateMap<BorrowBookRequest, BorrowTransaction>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => Guid.NewGuid()))
                .ForMember(dest => dest.BorrowDate, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.DueDate, opt => opt.MapFrom(src => DateTime.UtcNow.AddDays(src.LoanPeriodDays)))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => BorrowStatus.Borrowed));

            // Add these mappings For Reservation
            CreateMap<Reservation, ReservationDto>();
            CreateMap<CreateReservationRequest, Reservation>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => Guid.NewGuid()))
                .ForMember(dest => dest.ReservationDate, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.ExpiryDate, opt => opt.MapFrom(src => DateTime.UtcNow.AddDays(src.HoldDays)))
                .ForMember(dest => dest.Status, opt => opt.MapFrom(src => ReservationStatus.Active));


            // Add these mappings For Branch
            CreateMap<Branch, BranchDto>()
                .ForMember(dest => dest.OpeningTime, opt => opt.MapFrom(src => src.OpeningTime.ToString(@"hh\:mm")))
                .ForMember(dest => dest.ClosingTime, opt => opt.MapFrom(src => src.ClosingTime.ToString(@"hh\:mm")));

            CreateMap<CreateBranchRequest, Branch>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom(src => Guid.NewGuid()))
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => true))
                .ForMember(dest => dest.OpeningTime, opt => opt.MapFrom(src => TimeSpan.Parse(src.OpeningTime)))
                .ForMember(dest => dest.ClosingTime, opt => opt.MapFrom(src => TimeSpan.Parse(src.ClosingTime)))
                .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow));

            CreateMap<UpdateBranchRequest, Branch>()
                .ForMember(dest => dest.OpeningTime, opt => opt.MapFrom(src => TimeSpan.Parse(src.OpeningTime)))
                .ForMember(dest => dest.ClosingTime, opt => opt.MapFrom(src => TimeSpan.Parse(src.ClosingTime)))
                .ForMember(dest => dest.UpdatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));

            CreateMap<BranchInventory, BranchInventoryDto>()
                .ForMember(dest => dest.BranchName, opt => opt.MapFrom(src => src.Branch.Name))
                .ForMember(dest => dest.BookTitle, opt => opt.MapFrom(src => src.Book.Title))
                .ForMember(dest => dest.BookAuthor, opt => opt.MapFrom(src => src.Book.Author))
                .ForMember(dest => dest.BookISBN, opt => opt.MapFrom(src => src.Book.ISBN));
        }
    }
}
