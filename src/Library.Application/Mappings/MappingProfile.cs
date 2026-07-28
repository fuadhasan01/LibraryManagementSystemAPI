using AutoMapper;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Books;
using Library.Application.DTOs.Borrow;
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
        }
    }
}
