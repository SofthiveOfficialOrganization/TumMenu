using Application.Abstractions;
using Application.Categories.DTOs;
using Application.Common.Exceptions;
using Application.MenuDesigns.DTOs;
using Application.Menus.DTOs;
using Application.Stores.DTOs;
using Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Menus.Queries;

public sealed record GetActiveMenuBySlugQuery(
	string CompanySlug,
	string StoreSlug
) : IRequest<MenuDTO>;

public class GetActiveMenuBySlugHandler(
	IRepository<Store> repoStore,
	IRepository<Menu> repoMenu
) : IRequestHandler<GetActiveMenuBySlugQuery, MenuDTO>
{
	public async Task<MenuDTO> Handle(GetActiveMenuBySlugQuery req, CancellationToken ct)
	{
		var storeData = await repoStore.Query()
			.Where(store => store.Slug == req.StoreSlug && store.Company.Slug == req.CompanySlug)
			.Select(store => new
			{
				store.CompanyId,
				store.Company.DefaultMainMenuId,
				ActiveMenuId = store.Menus.Where(m => m.Status == MenuStatus.Active)
					.Select(m => (Guid?)m.Id).FirstOrDefault(),
				StoreId = store.Id,
				StoreName = store.Title,
				CompanyName = store.Company.Title,
				StoreSlug = store.Slug,
				CompanySlug = store.Company.Slug,
				StorePhoneNumber = store.PhoneNumber,
				StoreSecondaryPhoneNumber = store.SecondaryPhoneNumber,
				StoreFullAddress = store.Address == null ? null : store.Address.FullAddress,
				StoreLatitude = store.Address == null ? null : store.Address.Latitude,
				StoreLongitude = store.Address == null ? null : store.Address.Longitude,
				StoreLogoUrl = store.Medias
					.Where(m => !m.IsDeleted && m.Kind == MediaKind.Image && m.Slot == "logo")
					.OrderBy(m => m.SortOrder)
					.Select(m => m.MediaUrl)
					.FirstOrDefault(),
				StoreBannerUrl = store.Medias
					.Where(m => !m.IsDeleted && m.Kind == MediaKind.Image && m.Slot == "banner")
					.OrderBy(m => m.SortOrder)
					.Select(m => m.MediaUrl)
					.FirstOrDefault(),
				ShowRepresentativeImagesDisclaimer = store.ShowRepresentativeImagesDisclaimer,
				ShowPricesOnMenu = store.ShowPricesOnMenu,
				ShowMenuButton = store.ShowMenuButton,
				ShowSocialLinksOnMenu = store.ShowSocialLinksOnMenu,
				ShowPhoneNumberOnMenu = store.ShowPhoneNumberOnMenu,
				ShowAddressOnMenu = store.ShowAddressOnMenu,
				ShowCoverPhotoOnQrMenu = store.ShowCoverPhotoOnQrMenu,
				SocialLinks = store.SocialLinks
					.OrderBy(sl => sl.SortOrder)
					.Select(sl => new StoreSocialLinkDTO
					{
						Id = sl.Id,
						Platform = sl.Platform,
						DisplayName = sl.DisplayName,
						Url = sl.Url,
						SortOrder = sl.SortOrder
					})
					.ToList()
			})
			.FirstOrDefaultAsync(ct);

		if (storeData is null)
			throw new NotFoundAppException("Dükkan bulunamadı.");

		var menus = repoMenu.Query();
		if (storeData.ActiveMenuId is Guid activeId)
			menus = menus.Where(m => m.Id == activeId);
		else
			menus = menus.Where(m => m.CompanyId == storeData.CompanyId && m.Status == MenuStatus.MainMenu)
				.OrderByDescending(m => m.Id == storeData.DefaultMainMenuId)
				.ThenBy(m => m.CreatedAt);

		var menu = await menus.Select(m => new
		{
			m.Id,
			m.Title,
			m.CompanyId,
			m.MenuDesignId,
			m.MenuDesign,
			m.Status,
			Categories = m.Categories.Where(c => c.IsActive)
				.OrderBy(c => c.SortOrder)
				.Select(category => new CategoryDTO
				{
					Id = category.Id,
					MenuId = category.MenuId,
					CategoryLibraryItemId = category.CategoryLibraryItemId,
					ParentId = category.ParentId,
					SortOrder = category.SortOrder,
					IsActive = category.IsActive,
					CategoryLibraryItem = new CategoryLibraryItemDTO
					{
						Id = category.CategoryLibraryItem.Id,
						Title = category.CategoryLibraryItem.Title,
						Slug = category.CategoryLibraryItem.Slug,
						Description = category.CategoryLibraryItem.Description,
						IconKey = category.CategoryLibraryItem.IconKey,
						ImageUrl = category.CategoryLibraryItem.Medias
							.Where(m => m.Kind == MediaKind.Image)
							.OrderBy(m => m.SortOrder)
							.Select(m => m.MediaUrl)
							.FirstOrDefault()
					},
					ActiveProductCount = category.Products.Count(p => p.IsActive)
				}).ToList()
		}).FirstOrDefaultAsync(ct);

		if (menu is null)
			throw new NotFoundAppException("Bu dükkan için aktif bir menü bulunamadı.");

		var page = new MenuDTO
		{
			Id = menu.Id,
			StoreId = storeData.StoreId,
			StoreName = storeData.StoreName,
			CompanyName = storeData.CompanyName,
			StoreSlug = storeData.StoreSlug,
			CompanySlug = storeData.CompanySlug,
			StorePhoneNumber = storeData.StorePhoneNumber,
			StoreSecondaryPhoneNumber = storeData.StoreSecondaryPhoneNumber,
			StoreFullAddress = storeData.StoreFullAddress,
			StoreLatitude = storeData.StoreLatitude,
			StoreLongitude = storeData.StoreLongitude,
			StoreLogoUrl = storeData.StoreLogoUrl,
			StoreBannerUrl = storeData.StoreBannerUrl,
			ShowRepresentativeImagesDisclaimer = storeData.ShowRepresentativeImagesDisclaimer,
			ShowPricesOnMenu = storeData.ShowPricesOnMenu,
			ShowMenuButton = storeData.ShowMenuButton,
			ShowSocialLinksOnMenu = storeData.ShowSocialLinksOnMenu,
			ShowPhoneNumberOnMenu = storeData.ShowPhoneNumberOnMenu,
			ShowAddressOnMenu = storeData.ShowAddressOnMenu,
			ShowCoverPhotoOnQrMenu = storeData.ShowCoverPhotoOnQrMenu,
			SocialLinks = storeData.SocialLinks,
		};
		page.Title = menu.Title;
		page.CompanyId = menu.CompanyId;
		page.MenuDesignId = menu.MenuDesignId;
		page.MenuDesign = menu.MenuDesign?.ToDto();
		page.Status = menu.Status;
		page.IsDefaultCompanyMenu = storeData.DefaultMainMenuId == menu.Id;

		var children = menu.Categories.ToLookup(c => c.ParentId);
		foreach (var category in menu.Categories)
			category.SubCategories = children[category.Id].ToList();
		page.Categories = children[null].ToList();
		return page;
	}
}
