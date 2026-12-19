using Microsoft.EntityFrameworkCore;
using System.Windows;
using curs.Data;
using curs.Data.Models;

namespace curs.Services;

/// <summary>
/// объединяет основные действия с визиткой
/// </summary>
public sealed class CardEditorFacade
{
    private readonly ExportService exportService = new();

    // сохраняет визитку в базе
    public async Task SaveAsync(BusinessCard card)
    {
        var options = new DbContextOptionsBuilder<BusinessCardDbContext>().Options;
        using var context = new BusinessCardDbContext(options);
        var service = new CardService(context);

        await service.SaveAsync(card);
    }

    // загружает визитку из базы
    public async Task<BusinessCard?> LoadAsync(int id)
    {
        var options = new DbContextOptionsBuilder<BusinessCardDbContext>().Options;
        using var context = new BusinessCardDbContext(options);
        var service = new CardService(context);

        return await service.LoadAsync(id);
    }

    // загружает все визитки из базы
    public async Task<List<BusinessCard>> GetAllAsync()
    {
        var options = new DbContextOptionsBuilder<BusinessCardDbContext>().Options;
        using var context = new BusinessCardDbContext(options);
        var service = new CardService(context);

        return await service.GetAllAsync();
    }

    // сохраняет шаблон в базе
    public async Task SaveTemplateAsync(Template template)
    {
        var options = new DbContextOptionsBuilder<BusinessCardDbContext>().Options;
        using var context = new BusinessCardDbContext(options);

        var existingTemplate = await context.Templates
            .Include(item => item.Elements)
            .FirstOrDefaultAsync(item => item.Name == template.Name);

        if (existingTemplate == null)
        {
            context.Templates.Add(template);
        }
        else
        {
            existingTemplate.IsBuiltIn = template.IsBuiltIn;
            existingTemplate.WidthMm = template.WidthMm;
            existingTemplate.HeightMm = template.HeightMm;
            existingTemplate.BackgroundColor = template.BackgroundColor;
            existingTemplate.PreviewPath = template.PreviewPath;

            context.CardElements.RemoveRange(existingTemplate.Elements.ToList());
            existingTemplate.Elements.Clear();

            foreach (var element in template.Elements)
            {
                existingTemplate.Elements.Add(element);
            }
        }

        await context.SaveChangesAsync();
    }

    // загружает встроенные и пользовательские шаблоны
    public async Task<List<Template>> GetTemplatesAsync()
    {
        var options = new DbContextOptionsBuilder<BusinessCardDbContext>().Options;
        using var context = new BusinessCardDbContext(options);

        return await context.Templates
            .Include(template => template.Elements)
                .ThenInclude(element => element.TextProperties)
            .Include(template => template.Elements)
                .ThenInclude(element => element.ImageProperties)
            .OrderBy(template => template.Name)
            .ToListAsync();
    }

    // экспортирует элемент в png
    public void ExportPng(FrameworkElement element, string filePath)
    {
        exportService.ExportPng(element, filePath);
    }
}