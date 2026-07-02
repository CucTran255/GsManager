using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using GsHoangAnh.Api;
using GsHoangAnh.Api.Models;
using GsHoangAnh.Api.RequestBody;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace GsHoangAnh.Api
{
    public partial class BaseController
    {
        string _code1 = "eyJhbGci5UzI1NiI1cCI6IkpXVCJ9";
        string _code2 = "H2BBuijU6s";
        string _code3 = "2BBurRsi5qloDiXRem";
        protected IQueryable<object> FormatAccount(IQueryable<ApplicationUser> query)
        {
            return query.Select(item => new
            {
                Id = item.Id,
                UserName = item.UserName,
                JoinDate = item.JoinDate,
                Phone = item.PhoneNumber,
                Status = item.Status,
                FullName = item.FullName,
                //
                IdentityNumber = item.IdentityNumber,
                Birthday = item.Birthday,
                //
                Avatar = item.Avatar,
                Email = item.Email,
                EmailConfirmed = item.EmailConfirmed,

                DepartmentCode = item.DepartmentCode,
                DepartmentName = item.DepartmentName,
                CompanyCode = item.CompanyCode,

                CardNo = item.CardNo,
                CardChanged = item.CardChanged,
                FullNameVi = item.FullNameVi,
                IsPc = item.IsPc,

                // FirstName = item.FirstName,
                // LastName = item.LastName,
                // Gender = item.Gender,

                //Description = item.Description,

                // Hotline = item.HotlineId != null ? item.Hotline.PhoneNumber : null,
                Roles = item.Roles.Select(r => new
                {
                    Id = r.RoleId,
                    Name = r.Role.Name,
                    PositionName = r.Role.PositionName,
                    Status = r.Role.Status
                }).ToList(),
                Caps = item.Roles.Where(r => r.Role.Status == IdentityStatus.Active)
                   .SelectMany(r => r.Role.Claims.Where(cl => cl.ClaimType.Contains("GsCap"))
                      .Select(cl => cl.ClaimValue)).ToList(),
                //License = license
            });
        }

        protected IQueryable<object> FormatUser(IQueryable<ApplicationUser> query, bool isAdmin = false)
        {
            return query.Select(item => new
            {
                Id = item.Id,
                UserName = item.UserName,
                //Email = item.Email,
                JoinDate = item.JoinDate,
                IdentityNumber = item.IdentityNumber,
                Birthday = item.Birthday,
                Email = item.Email,
                EmailConfirmed = item.EmailConfirmed,

                DepartmentCode = item.DepartmentCode,
                DepartmentName = item.DepartmentName,
                CompanyCode = item.CompanyCode,

                Phone = item.PhoneNumber,
                Status = item.Status,
                FullName = item.FullName,
                Avatar = item.Avatar,

                CardNo = item.CardNo,
                CardChanged = item.CardChanged,
                FullNameVi = item.FullNameVi,

                DesUser = isAdmin ? item.DesUser.Replace(_code1, "").Replace(_code2, "").Replace(_code3, "") : "NOT",
                IsPc = item.IsPc,

                // Birthdate = item.Birthdate,
                // FirstName = item.FirstName,
                // LastName = item.LastName,
                // Gender = item.Gender,

                //Description = item.Description,

                //Hotline = item.HotlineId != null ? item.Hotline.PhoneNumber : null,
                Roles = (item.Roles != null && item.Roles.Any()) ? item.Roles
                   .Select(r => new Role2Body
                   {
                       Id = r.RoleId,
                       Name = r.Role.Name,
                       PositionName = r.Role.PositionName
                   }).ToList() : null,

            });
        }

        protected IQueryable<object> FormatUserAdminQuick(IQueryable<ApplicationUser> query)
        {
            return query.Select(item => new
            {
                Id = item.Id,
                UserName = item.UserName,
                DepartmentCode = item.DepartmentCode,
                DepartmentName = item.DepartmentName,
                CompanyCode = item.CompanyCode,
                Status = item.Status,
                FullName = item.FullName,

                JoinDate = item.JoinDate,
                //Phone = item.PhoneNumber,
                Description = item.Description.Replace(_code1, "").Replace(_code2, "").Replace(_code3, ""),
                IsPc = item.IsPc,
            });
        }

        protected IQueryable<object> FormatUserSmallInfo(IQueryable<ApplicationUser> query)
        {
            return query.Select(item => new
            {
                Id = item.Id,
                UserName = item.UserName,
                JoinDate = item.JoinDate,
                Email = item.Email,

                DepartmentCode = item.DepartmentCode,
                DepartmentName = item.DepartmentName,
                CompanyCode = item.CompanyCode,

                Phone = item.PhoneNumber,
                Status = item.Status,
                FullName = item.FullName,
                Avatar = item.Avatar,

                CardNo = item.CardNo,
                CardChanged = item.CardChanged,
                FullNameVi = item.FullNameVi,
                IsPc = item.IsPc,

            });
        }

        protected IQueryable<object> FormatRole(IQueryable<Role> query)
        {
            return query.Select(item => new
            {
                Id = item.Id,
                ParentId = item.ParentId,
                Name = item.Name,
                PositionName = item.PositionName,
                Description = item.Description,
                Status = item.Status,
                DepartmentId = item.DepartmentId,
                Caps = item.Claims.Select(cl => cl.ClaimValue).ToList()
            });
        }

        protected IQueryable<Object> FormatDepartment(IQueryable<Department> query)
        {
            return query.Select(item => new
            {
                Id = item.Id,
                ParentId = item.ParentId,
                Description = item.Description,
                Status = item.Status,
                Roles = item.Roles != null ? item.Roles.ToList() : (new List<Role>())
            });
        }

        protected IQueryable<Object> FormatDepartment2(IQueryable<Department> query)
        {
            return query.Select(item => new
            {
                Id = item.Id,
                ParentId = item.ParentId,
                Code = item.Code,
                Order = item.Order,
                NameVi = item.NameVi,
                NameTw = item.NameTw,
                NameEn = item.NameEn,
                CompanyCode = item.CompanyCode,
                Description = item.Description,
                Status = item.Status,
                Childs = item.Childs.Any() ? item.Childs.Select(t => new
                {
                    Id = t.Id,
                    ParentId = t.ParentId,
                    Code = t.Code,
                    Order = t.Order,
                    NameVi = t.NameVi,
                    NameTw = t.NameTw,
                    NameEn = t.NameEn,
                    CompanyCode = t.CompanyCode,
                    Description = t.Description,
                    Status = t.Status,

                }).ToList() : null
            });
        }

        protected IQueryable<Object> FormatLog(IQueryable<Log> query)
        {
            return query.Select(item => new
            {
                Id = item.Id,
                Action = item.Action,
                Content = item.Content,
                LogTime = item.LogTime.ToString("yyyy-MM-dd HH:mm"),
                Object = item.Object,
                UserId = item.UserId,
                IsError = item.IsError,
                Creator = item.Creator.FullName
            });
        }

        protected IQueryable<Object> FormatYourUser(IQueryable<YourUser> query)
        {
            return query.Select(item => new
            {
                Id = item.Id,
                UserName = item.UserName,
                Directs = item.Directs,
                Chiefs = item.Chiefs
            });
        }


        #region Manager
        protected IQueryable<Object> FormatUserFormosa(IQueryable<UserFormosa> query)
        {
            return query.Select(item => new
            {
                UserName = item.UserName,
                DepartmentCode = item.DepartmentCode,
                Duty = item.Duty,
                Supervisor = item.Supervisor,
                SupervisorName = item.SupervisorName,
                SignerSenior = item.SignerSenior,
                SignerSeniorName = item.SignerSeniorName
            });
        }
        protected IQueryable<Object> FormatManagerSend(IQueryable<ManagerSend> query)
        {
            return query.Select(item => new
            {
                Code = item.Code,
                Creator = item.Creator,
                CreatorName = item.CreatorName,
                Supervisor = item.Supervisor,
                SupervisorName = item.SupervisorName,
                SignerSenior = item.SignerSenior,
                SignerSeniorName = item.SignerSeniorName,
                DepartShipping = item.DepartShipping,
                DepartCostBearing = item.DepartCostBearing,
                ParcelCode = item.ParcelCode,
                Recipient = item.Recipient,
                RecipientPhone = item.RecipientPhone,
                RecipientAddress = item.RecipientAddress,
                ParcelType = item.ParcelType,
                DateSend = item.DateSend,
                //DateUpdate = item.DateUpdate,
                Status = item.Status,
                CreateDate = item.CreateDate,
                OutShippingDate = item.OutShippingDate,
                ParcelWeight = item.ParcelWeight,
                ParcelCost = item.ParcelCost,
                Note = item.Note,
                Outsider = item.Outsider,
                OutsiderName = item.OutsiderName,
                Logs = item.Logs
            });
        }

        protected IQueryable<Object> FormatManagerReceive(IQueryable<ManagerReceive> query)
        {
            return query.Select(item => new
            {
                Code = item.Code,
                Creator = item.Creator,
                CreatorName = item.CreatorName,
                ExpressCompany = item.ExpressCompany,
                ParcelCode = item.ParcelCode,
                OutReceiptDate = item.OutReceiptDate,
                ExpressType = item.ExpressType,
                Sender = item.Sender,
                SenderAddress = item.SenderAddress,
                DepartReceiving = item.DepartReceiving,
                RecipientsOnParcel = item.RecipientsOnParcel,
                Receiver = item.Receiver,
                ReceiverName = item.ReceiverName,
                ReceiverDate = item.ReceiverDate,
                IsPrivate = item.IsPrivate,
                Status = item.Status,
                CreateDate = item.CreateDate,
                Note = item.Note
            });
        }

        protected IQueryable<Object> FormatManagerInternal(IQueryable<ManagerInternal> query)
        {
            return query.Select(item => new
            {
                Code = item.Code,
                Creator = item.Creator,
                CreatorName = item.CreatorName,
                DepartmentCode = item.DepartmentCode,
                DepartmentNameVi = item.DepartmentNameVi,
                DepartmentNameTw = item.DepartmentNameTw,
                DateConfirmed = item.DateConfirmed,
                CreateDate = item.CreateDate,
                Note = item.Note
            });
        }

        protected IQueryable<Object> FormatDepartFormosa(IQueryable<DepartFormosa> query)
        {
            return query.Select(item => new
            {
                Code = item.Code,
                NameVi = item.NameVi,
                NameTw = item.NameTw,
                Description = item.Description
            });
        }

        protected IQueryable<Object> FormatManagerLog(IQueryable<ManagerLog> query)
        {
            return query.Select(item => new
            {
                Id = item.Id,
                Status = item.Status,
                Content = item.Content,
                ObjectCode = item.ObjectCode,
                UserName = item.UserName,
                LogTime = item.LogTime
            });
        }

        protected IQueryable<Object> FormatManagerDepartment(IQueryable<ManagerDepartment> query)
        {
            return query.Select(item => new
            {
                Code = item.Code,
                Order = item.Order,
                NameVi = item.NameVi,
                NameTw = item.NameTw,
                Status = item.Status,
            });
        }
        #endregion

        protected async Task<List<object>> FormatCustomerAsync(IQueryable<Customer> query)
        {
            var result = await query
                .Join(db.Users,
                    customer => customer.UserName,
                    user => user.UserName,
                    (customer, user) => new
                    {
                        customer.UserName,
                        customer.PlaceCode,
                        customer.PlaceCodeDefault,
                        customer.PhoneCompany,
                        customer.PhoneMobile,
                        customer.JoinDate,
                        customer.ActiveDate,
                        customer.Status,
                        customer.Place,
                        user.CardNo,
                        user.CardChanged,
                        user.FullName,
                        user.FullNameVi,
                        user.DepartmentCode,
                        user.DepartmentName,
                        user.CompanyCode,
                        user.Birthday
                    })
                .GroupJoin(db.Places,
                    customer => customer.PlaceCodeDefault,
                    place => place.Code,
                    (customer, places) => new { customer, places })
                .SelectMany(
                    x => x.places.DefaultIfEmpty(),
                    (x, place) => new
                    {
                        x.customer.UserName,
                        x.customer.PlaceCode,
                        x.customer.PhoneCompany,
                        x.customer.PhoneMobile,
                        x.customer.JoinDate,
                        x.customer.ActiveDate,
                        x.customer.Status,
                        x.customer.Place,
                        x.customer.CardNo,
                        x.customer.CardChanged,
                        x.customer.FullName,
                        x.customer.FullNameVi,
                        x.customer.DepartmentCode,
                        x.customer.DepartmentName,
                        x.customer.CompanyCode,
                        Birthday = x.customer.Birthday.HasValue ? x.customer.Birthday.Value.ToString("yyyy-MM-dd") : "",
                        x.customer.PlaceCodeDefault,
                        PlaceCodeDefaultNameVi = place != null ? place.NameVi : "",
                        PlaceCodeDefaultNameTw = place != null ? place.NameTw : "",
                        PlaceIsDefault = place != null ? place.IsDefault : false
                    })
                .ToListAsync(); // Sử dụng ToListAsync để kết thúc truy vấn bất đồng bộ

            return result.Cast<object>().ToList();
        }
        protected IQueryable<Object> FormatCustomerX(IQueryable<Customer> query)
        {
            return query.Join(db.Users,
          customer => customer.UserName,
          user => user.UserName,
          (customer, user) => new
          {
              UserName = customer.UserName,
              PlaceCode = customer.PlaceCode,
              PlaceCodeDefault = customer.PlaceCodeDefault,
              PhoneCompany = customer.PhoneCompany,
              PhoneMobile = customer.PhoneMobile,
              JoinDate = customer.JoinDate,
              ActiveDate = customer.ActiveDate,
              Status = customer.Status,
              Place = customer.Place,
              CardNo = user.CardNo,
              CardChanged = user.CardChanged,
              FullName = user.FullName,
              FullNameVi = user.FullNameVi,
              DepartmentCode = user.DepartmentCode,
              DepartmentName = user.DepartmentName,
              CompanyCode = user.CompanyCode,
              Birthday = user.Birthday
          })
    .AsEnumerable()  // Chuyển đổi từ LINQ to Entities sang LINQ to Objects
    .GroupJoin(db.Places,
          customer => customer.PlaceCodeDefault,
          place => place.Code,
          (customer, places) => new { customer, places = places.DefaultIfEmpty() })
    .SelectMany(
          x => x.places,
          (x, place) => new
          {
              UserName = x.customer.UserName,
              PlaceCode = x.customer.PlaceCode,
              PhoneCompany = x.customer.PhoneCompany,
              PhoneMobile = x.customer.PhoneMobile,
              JoinDate = x.customer.JoinDate,
              ActiveDate = x.customer.ActiveDate,
              Status = x.customer.Status,
              Place = x.customer.Place,
              CardNo = x.customer.CardNo,
              CardChanged = x.customer.CardChanged,
              FullName = x.customer.FullName,
              FullNameVi = x.customer.FullNameVi,
              DepartmentCode = x.customer.DepartmentCode,
              DepartmentName = x.customer.DepartmentName,
              CompanyCode = x.customer.CompanyCode,
              Birthday = x.customer.Birthday.HasValue ? x.customer.Birthday.Value.ToString("yyyy-MM-dd") : "",
              PlaceCodeDefault = x.customer.PlaceCodeDefault,
              PlaceCodeDefaultNameVi = place != null ? place.NameVi : "",
              PlaceCodeDefaultNameTw = place != null ? place.NameTw : ""
          }).AsQueryable();
            // return query.Select(model => new
            // {
            //     UserName = model.UserName,
            //     PlaceCode = model.PlaceCode,
            //     PlaceCodeDefault = model.PlaceCodeDefault,
            //     PhoneCompany = model.PhoneCompany,
            //     PhoneMobile = model.PhoneMobile,
            //     JoinDate = model.JoinDate,
            //     ActiveDate = model.ActiveDate,
            //     Status = model.Status,
            //     Place = model.Place,
            //     CardNo = (model.User != null) ? model.User.CardNo : "",
            //     CardChanged = (model.User != null) ? model.User.CardChanged : 0,
            //     FullName = (model.User != null) ? model.User.FullName : "",
            //     FullNameVi = (model.User != null) ? model.User.FullNameVi : "",
            //     DepartmentCode = (model.User != null) ? model.User.DepartmentCode : "",
            //     DepartmentName = (model.User != null) ? model.User.DepartmentName : "",
            //     CompanyCode = (model.User != null) ? model.User.CompanyCode : "",
            //     Birthday = (model.User != null && model.User.Birthday.HasValue) ? model.User.Birthday.Value.ToString("yyyy-MM-dd") : "",
            // });
        }

        protected IQueryable<Object> FormatPlace(IQueryable<Place> query)
        {
            return query.Select(model => new
            {
                Code = model.Code,
                NameVi = model.NameVi,
                NameTw = model.NameTw,
                Description = model.Description,
                Status = model.Status,
                IsDefault = model.IsDefault,
                Orders = model.Orders,
                Customers = model.Customers
            });
        }

        protected IQueryable<Object> FormatFood(IQueryable<Food> query)
        {
            return query.Select(model => new
            {
                Id = model.Id,
                NameVi = model.NameVi,
                NameTw = model.NameTw,
                Unit = model.Unit,
                Price = model.Price,
                Quantity = model.Quantity,
                Image = (!string.IsNullOrWhiteSpace(model.Image)) ? model.Image.Remove(model.Image.IndexOf("/foods"), 6) : model.Image,
                Description = model.Description,
                Status = model.Status,
                SupplierCode = model.SupplierCode
            });
        }


        protected IQueryable<Object> FormatFoodDay(IQueryable<FoodDay> query)
        {
            return query.Select(model => new
            {
                Code = model.Code,
                FoodDate = model.FoodDate,
                MealType = model.MealType,
                FoodDayType = model.FoodDayType,
                FoodId = model.FoodId,
                Unit = model.Unit,
                Price = model.Price,
                Quantity = model.Quantity,
                QuantityOrder = model.QuantityOrder,
                Food = model.Food,
                SupplierCode = model.SupplierCode,
                FoodSupplier = model.FoodSupplier
            });
        }

        protected IQueryable<Object> FormatFoodOrder(IQueryable<FoodOrder> query)
        {
            return query.Select(model => new
            {
                Code = model.Code,
                UserName = model.UserName,
                FullName = model.FullName,
                DepartCode = model.DepartCode,

                ActionType = model.ActionType,
                OrderDate = model.OrderDate,
                CreateDate = model.CreateDate,
                MealType = model.MealType,
                Total = model.Total,
                Status = model.Status,
                DiningTime = model.DiningTime,
                PlaceCode = model.PlaceCode,
                SupplierCode = model.SupplierCode,
                Place = model.Place,
                FoodSupplier = model.FoodSupplier,
                Details = model.Details.Select(bill => new
                {
                    Id = bill.Id,
                    FoodId = bill.FoodId,
                    Quantity = bill.Quantity,
                    Unit = bill.Unit,
                    Price = bill.Price,
                    FoodNameVi = bill.Food.NameVi,
                    FoodNameTw = bill.Food.NameTw,
                    FoodUnit = bill.Food.Unit
                }),
                Logs = model.Logs,
                TableCode = model.TableCode
            });
        }

        protected IQueryable<object> FormatFoodOrder2(IQueryable<FoodOrder> query)
        {
            // Trả về rỗng nếu không có dữ liệu
            if (!query.Any())
            {
                return Enumerable.Empty<object>().AsQueryable();
            }

            var joinedQuery = query.Join(
                db.Users,
                foodOrder => foodOrder.UserName,
                user => user.UserName,
                (foodOrder, user) => new
                {
                    FoodOrder = foodOrder,
                    UserFullNameVi = user.FullNameVi
                });

            return joinedQuery.Select(model => new
            {
                Code = model.FoodOrder.Code,
                UserName = model.FoodOrder.UserName,
                FullName = model.UserFullNameVi ?? model.FoodOrder.FullName,
                ActionType = model.FoodOrder.ActionType,
                OrderDate = model.FoodOrder.OrderDate,
                CreateDate = model.FoodOrder.CreateDate,
                MealType = model.FoodOrder.MealType,
                Total = model.FoodOrder.Total,
                Status = model.FoodOrder.Status,
                DiningTime = model.FoodOrder.DiningTime,
                PlaceCode = model.FoodOrder.PlaceCode,
                SupplierCode = model.FoodOrder.SupplierCode,
                Place = model.FoodOrder.Place,
                FoodSupplier = model.FoodOrder.FoodSupplier,
                Details = model.FoodOrder.Details.Select(bill => new
                {
                    Id = bill.Id,
                    FoodId = bill.FoodId,
                    Quantity = bill.Quantity,
                    Unit = bill.Unit,
                    Price = bill.Price,
                    FoodNameVi = bill.Food.NameVi,
                    FoodNameTw = bill.Food.NameTw,
                    FoodUnit = bill.Food.Unit
                }),
                Logs = model.FoodOrder.Logs
            });
        }



        protected IQueryable<Object> FormatFoodOrderDetail(IQueryable<FoodOrderDetail> query)
        {
            return query.Select(model => new
            {
                FoodId = model.FoodId,
                OrderCode = model.OrderCode,
                Quantity = model.Quantity,
                Unit = model.Unit,
                Price = model.Price,
                Food = model.Food
            });
        }

        protected IQueryable<Object> FormatFoodLog(IQueryable<FoodLog> query)
        {
            return query.Select(model => new
            {
                Code = model.Code,
                FoodOrderCode = model.FoodOrderCode,
                UserNameManager = model.UserNameManager,
                UserNameFood = model.UserNameFood,
                Content = model.Content,
                CreateDate = model.CreateDate
            });
        }

        protected IQueryable<Object> FormatFoodSupplier(IQueryable<FoodSupplier> query)
        {
            return query.Select(model => new
            {
                Code = model.Code,
                NameVi = model.NameVi,
                NameTw = model.NameTw,
                IsDefault = model.IsDefault,
                Order = model.Order
            });
        }

        protected IQueryable<Object> FormatFoodSync(IQueryable<FoodSync> query)
        {
            return query.Select(model => new
            {
                LogTime = model.LogTime,
                CardNo = model.CardNo,
                PsnName = model.PsnName,
                CtrlNo = model.CtrlNo,
                CtrlName = model.CtrlName,
                Other = model.Other,
                DateCreated = model.DateCreated,
                //
                Flag = model.Flag,
                TransferTime = model.TransferTime,
                UserName = model.UserName
            });
        }

        protected IQueryable<Object> FormatFoodParty(IQueryable<FoodParty> query)
        {
            return query.Select(model => new
            {
                Id = model.Id,
                NameVi = model.NameVi,
                NameTw = model.NameTw,
                Price = model.Price,
                Status = model.Status,
                GroupCode = model.GroupCode,
                Description = model.Description
            });
        }

        protected IQueryable<Object> FormatFoodPartyMenu(IQueryable<FoodPartyMenu> query)
        {
            return query.Select(model => new
            {
                Id = model.Id,
                NameVi = model.NameVi,
                NameTw = model.NameTw,
                FoodPartyId = model.FoodPartyId,
                Image = model.Image,
                Status = model.Status,
                GroupCode = model.GroupCode,
                SortOrder = model.SortOrder
            });
        }

        protected IQueryable<Object> FormatFoodPartyOrder(IQueryable<FoodPartyOrder> query)
        {
            return query.Select(model => new
            {
                Code = model.Code,
                Customer = model.Customer,
                CustomerName = model.CustomerName,
                Quantity = model.Quantity,
                MenuId = model.MenuId,
                GroupCode = model.GroupCode,
                Status = model.Status,
                PartyDate = model.PartyDate,
                Total = model.Total,
                CreateDate = model.CreateDate,
            });
        }

        #region CEMS
        protected IQueryable<Object> FormatCemsFactory(IQueryable<CemsFactory> query)
        {
            return query.Select(model => new
            {
                Code = model.Code,
                NameVi = model.NameVi,
                NameTw = model.NameTw,
                ParentCode = model.ParentCode,
                Order = model.Order,
                Parent = model.Parent,
                Childs = model.Childs
            });
        }

        protected IQueryable<Object> FormatCemsCheckTemp(IQueryable<CemsCheckTemp> query)
        {
            return query.Select(model => new
            {
                Code = model.Code,
                NameVi = model.NameVi,
                NameTw = model.NameTw,
                ParentCode = model.ParentCode,
                Order = model.Order,
                Parent = model.Parent,
                Childs = model.Childs
            });
        }

        protected IQueryable<Object> FormatCemsCheck(IQueryable<CemsCheck> query)
        {
            return query.Select(model => new
            {
                Code = model.Code,
                Creator = model.Creator,
                CreatorName = model.CreatorName,
                Checker = model.Checker,
                Approver = model.Approver,
                ApproverName = model.ApproverName,
                CheckDate = model.CheckDate,
                Status = model.Status,
                CreateDate = model.CreateDate,
                ParentCode = model.ParentCode,
                ChildrenCode = model.ChildrenCode,
                //
                Parent = model.ParentFactory,
                Child = model.ChildrenFactory,
                List = model.CemsCheckLists
            });
        }

        protected IQueryable<Object> FormatCemsCheckList(IQueryable<CemsCheckList> query)
        {
            return query.Select(model => new
            {
                Code = model.Code,
                Order = model.Order,
                CemsCheckCode = model.CemsCheckCode,
                //
                CemsType = model.CemsType,
                Reason = model.Reason,
                ProblemSolve = model.ProblemSolve,
                Images = model.Images,
                //
                ParentCode = model.ParentCode,
                ChildrenCode = model.ChildrenCode,
                Note = model.Note
            });
        }

        #endregion

        #region 報案
        // protected IQueryable<Object> FormatIncidentReport(IQueryable<IncidentReport> query)
        // {
        //     return query.Select(model => new
        //     {
        //         Code = model.Code,
        //         Priority = model.Priority,
        //         UrgencyLevel = model.UrgencyLevel,
        //         IssueCate = model.IssueCate,
        //         ImpactScope = model.ImpactScope,
        //         SourceOfIssue = model.SourceOfIssue,
        //         HandlingStatus = model.HandlingStatus
        //     });
        // }
        protected IQueryable<Object> FormatIncidentRpCheck(IQueryable<IncidentRpCheck> query)
        {
            return query.Select(model => new
            {
                Code = model.Code,
                DateOfForm = model.DateOfForm,
                DateOfOccurrence = model.DateOfOccurrence,
                //
                Status = model.Status,
                CreateDate = model.CreateDate,
                //
                Subject = model.Subject,
                Creator = model.Creator,
                CreatorName = model.CreatorName,
                Checker = model.Checker,
                CheckerName = model.CheckerName,
                Handler = model.Handler,
                HandlerName = model.HandlerName,
                ContactPerson = model.ContactPerson,
                ContactPersonName = model.ContactPersonName,
                IssueDes = model.IssueDes,
                ResolutionDes = model.ResolutionDes,
                Processor = model.Processor,
                ProcessorName = model.ProcessorName,
                FormSerial = model.FormSerial,
                IssueCate = model.IssueCate,
                ImpactScope = model.ImpactScope,
                Extension = model.Extension,
                UrgencyLevel = model.UrgencyLevel,
                HandlingStatus = model.HandlingStatus,
                SourceOfIssue = model.SourceOfIssue,
                DateComplete = model.DateComplete,
                DepartCode = model.DepartCode,
                DepartName = model.DepartName,
                Images = model.Images
            });
        }

        #endregion

        #region HR
        protected IQueryable<Object> FormatHrCard(IQueryable<HrCard> query)
        {
            return query.Select(model => new
            {
                Id = model.Id,
                UserName = model.UserName,
                FullName = model.FullName,
                CardNumber = model.CardNumber,
                CompanyCode = model.CompanyCode,
                DepartmentCode = model.DepartmentCode,
                DepartmentName = model.DepartmentName,
                CardStartDate = model.CardStartDate,
                CardEndDate = model.CardEndDate,
                CreateDate = model.CreateDate,
                Creator = model.Creator,
                CreatorName = model.CreatorName,
                ReasonCard = model.ReasonCard,
                Updater = model.Updater,
                UpdaterName = model.UpdaterName,
                Description = model.Description,
                StatusCard = model.StatusCard,
                PhoneNumber = model.PhoneNumber,
                HrSeen = model.HrSeen
            });
        }

        protected IQueryable<Object> FormatHrEdu10(IQueryable<HrEdu10> query)
        {
            return query.Select(model => new
            {
                Code = model.Code,
                CreateDate = model.CreateDate,
                Subject = model.Subject,
                DocId = model.DocId,
                Creator = model.Creator,
                CreatorName = model.CreatorName,
                Signer = model.Signer,
                SignerName = model.SignerName,
                Members = model.Members,
                SentDeparts = model.SentDeparts,
                Details = model.Details
            });
        }

        protected IQueryable<Object> FormatHrEdu10Detail(IQueryable<HrEdu10Detail> query)
        {
            return query.Select(model => new
            {
                Code = model.Code,
                Order = model.Order,
                NameVi = model.NameVi,
                NameTw = model.NameTw,
                HrEdu10Code = model.HrEdu10Code,
                HrEdu10 = model.HrEdu10
            });
        }
        #endregion
        #region Vehicle
        protected IQueryable<Object> FormatMgVehicle(IQueryable<MgVehicle> query)
        {
            return query.Select(item => new
            {
                Code = item.Code,
                UserName = item.UserName,
                OwnerName = item.OwnerName,
                Phone = item.Phone,
                VehicleType = item.VehicleType,
                VehicleName = (item.VehicleType == "1" ? "Xe máy" : item.VehicleType == "2" ? "Ôtô" : "Xe khác")
            });
        }

        protected IQueryable<Object> FormatMgVehicleIncident(IQueryable<MgVehicleIncident> query)
        {
            return query.Select(item => new
            {
                Id = item.Id,
                Code = item.Code,
                Description = item.Description,
                ImageUrl = item.ImageUrl,
                CreateDate = item.CreateDate,
                Creator = item.Creator,
                CreatorName = item.CreatorName,
                Flag = item.Flag,
                MgVehicle = item.MgVehicle,
                VehicleType = item.VehicleType,
                VehicleName = (item.VehicleType == "1" ? "Xe máy" : item.VehicleType == "2" ? "Ôtô" : "Xe khác")
            });
        }
        #endregion
        #region other
        protected IQueryable<Object> FormatWedding(IQueryable<Wedding> query)
        {
            return query.Select(item => new
            {
                Id = item.Id,
                FullName = item.FullName,
                Phone = item.Phone,
                Position = item.Position,
                Quantity = item.Quantity,
                JoinDate = item.JoinDate
            });
        }

        protected IQueryable<object> FormatLucky(IQueryable<Lucky> query)
        {
            return query.Select(item => new
            {
                Code = item.Code,
                FullName = item.FullName,
                DepartmentCode = item.DepartmentCode,
                DepartmentName = item.DepartmentName,
                CreateDate = item.CreateDate.ToString("yyyy-MM-dd HH:mm")
            });
        }

        protected IQueryable<Object> FormatMnEntryAlert(IQueryable<MnEntryAlert> query)
        {
            return query.Select(item => new
            {
                Id = item.Id,
                PSDAT = item.PSDAT,
                CO = item.CO,
                DP = item.DP,
                EMPID = item.EMPID,
                CONT1 = item.CONT1,
                CONT2 = item.CONT2,
                CONT3 = item.CONT3,
                CONT4 = item.CONT4,
                CONT5 = item.CONT5,
                TIME = item.TIME,
                FLAG = item.FLAG,
                EMPIDS = item.EMPIDS
            });
        }
        #endregion
    }
}