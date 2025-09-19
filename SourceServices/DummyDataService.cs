// <copyright file="DummyDataService.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

using Microsoft.Extensions.Logging;
using DocuSync.AI.Application.Interfaces;

namespace DocuSync.AI.SourceServices
{
    /// <summary>
    /// Dummy service for demonstration and testing purposes
    /// </summary>
    public interface IDummyDataService
    {
        Task<string> GetDummyDataAsync(string key);
        Task<List<string>> GetAllDummyDataAsync();
        Task<bool> SaveDummyDataAsync(string key, string value);
        Task<bool> DeleteDummyDataAsync(string key);
    }

    /// <summary>
    /// Implementation of dummy data service
    /// </summary>
    public class DummyDataService : IDummyDataService
    {
        private readonly ILogger<DummyDataService> _logger;
        private readonly Dictionary<string, string> _dummyData;

        /// <summary>
        /// Initializes a new instance of the <see cref="DummyDataService"/> class.
        /// </summary>
        /// <param name="logger">The logger instance</param>
        public DummyDataService(ILogger<DummyDataService> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _dummyData = new Dictionary<string, string>
            {
                { "sample1", "This is sample data 1" },
                { "sample2", "This is sample data 2" },
                { "sample3", "This is sample data 3" }
            };
        }

        /// <summary>
        /// Retrieves dummy data by key
        /// </summary>
        /// <param name="key">The key to search for</param>
        /// <returns>The dummy data value or null if not found</returns>
        public async Task<string> GetDummyDataAsync(string key)
        {
            try
            {
                _logger.LogInformation("Retrieving dummy data for key: {Key}", key);
                
                await Task.Delay(100); // Simulate async operation
                
                if (_dummyData.TryGetValue(key, out var value))
                {
                    _logger.LogInformation("Found dummy data for key: {Key}", key);
                    return value;
                }
                
                _logger.LogWarning("No dummy data found for key: {Key}", key);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving dummy data for key: {Key}", key);
                throw;
            }
        }

        /// <summary>
        /// Retrieves all dummy data
        /// </summary>
        /// <returns>List of all dummy data values</returns>
        public async Task<List<string>> GetAllDummyDataAsync()
        {
            try
            {
                _logger.LogInformation("Retrieving all dummy data");
                
                await Task.Delay(200); // Simulate async operation
                
                var result = _dummyData.Values.ToList();
                _logger.LogInformation("Retrieved {Count} dummy data items", result.Count);
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all dummy data");
                throw;
            }
        }

        /// <summary>
        /// Saves dummy data with the specified key and value
        /// </summary>
        /// <param name="key">The key to save</param>
        /// <param name="value">The value to save</param>
        /// <returns>True if saved successfully, false otherwise</returns>
        public async Task<bool> SaveDummyDataAsync(string key, string value)
        {
            try
            {
                _logger.LogInformation("Saving dummy data for key: {Key}", key);
                
                await Task.Delay(150); // Simulate async operation
                
                _dummyData[key] = value;
                _logger.LogInformation("Successfully saved dummy data for key: {Key}", key);
                
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving dummy data for key: {Key}", key);
                return false;
            }
        }

        /// <summary>
        /// Deletes dummy data by key
        /// </summary>
        /// <param name="key">The key to delete</param>
        /// <returns>True if deleted successfully, false otherwise</returns>
        public async Task<bool> DeleteDummyDataAsync(string key)
        {
            try
            {
                _logger.LogInformation("Deleting dummy data for key: {Key}", key);
                
                await Task.Delay(100); // Simulate async operation
                
                var removed = _dummyData.Remove(key);
                
                if (removed)
                {
                    _logger.LogInformation("Successfully deleted dummy data for key: {Key}", key);
                }
                else
                {
                    _logger.LogWarning("No dummy data found to delete for key: {Key}", key);
                }
                
                return removed;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting dummy data for key: {Key}", key);
                return false;
            }
        }
    }
}