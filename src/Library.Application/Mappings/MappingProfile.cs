using AutoMapper;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Books;
using Library.Application.DTOs.Members;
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

            // Add these mappings
            CreateMap<Member, MemberDto>();
            CreateMap<CreateMemberRequest, User>();
            CreateMap<CreateMemberRequest, Member>()
                .ForMember(dest => dest.MembershipDate, opt => opt.MapFrom(src => DateTime.UtcNow))
                .ForMember(dest => dest.MembershipExpiryDate, opt => opt.MapFrom(src => DateTime.UtcNow.AddYears(1)))
                .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => true))
                .ForMember(dest => dest.OutstandingFines, opt => opt.MapFrom(src => 0))
                .ForMember(dest => dest.CurrentBorrowedCount, opt => opt.MapFrom(src => 0));
            CreateMap<UpdateMemberRequest, Member>();
        }
    }
}
