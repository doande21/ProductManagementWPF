// ProductManagementWPF/ViewModels/ProductViewModel.cs (implement INotifyPropertyChanged)
using ProductManagementWPF.ViewModels;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;

public class ProductViewModel : ViewModelBase
{
    private int _id;
    public int Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    private string _name;
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    private decimal _price;
    public decimal Price
    {
        get => _price;
        set => SetProperty(ref _price, value);
    }

    private string _description;
    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    // Constructor for mapping Product model to ViewModel
    public ProductViewModel(Product product)
    {
        Id = product.Id;
        Name = product.Name;
        Price = product.Price;
        Description = product.Description;
    }

    public ProductViewModel() { } // Default constructor for new products

    // Method to convert back to Product model
    public Product ToProductModel()
    {
        return new Product
        {
            Id = Id,
            Name = Name,
            Price = Price,
            Description = Description
        };
    }
}

// ProductManagementWPF/ViewModels/MainViewModel.cs (implement INotifyPropertyChanged)
public class MainViewModel : ViewModelBase
{
    private readonly IProductService _productService;

    private ObservableCollection<ProductViewModel> _products;
    public ObservableCollection<ProductViewModel> Products
    {
        get => _products;
        set => SetProperty(ref _products, value);
    }

    private ProductViewModel _selectedProduct;
    public ProductViewModel SelectedProduct
    {
        get => _selectedProduct;
        set => SetProperty(ref _selectedProduct, value);
    }

    private ProductViewModel _currentProduct; // For editing/adding
    public ProductViewModel CurrentProduct
    {
        get => _currentProduct;
        set => SetProperty(ref _currentProduct, value);
    }

    private bool _isEditing;
    public bool IsEditing
    {
        get => _isEditing;
        set => SetProperty(ref _isEditing, value);
    }

    public ICommand AddCommand { get; }
    public ICommand EditCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand CancelCommand { get; }
    public ICommand SearchCommand { get; }

    private string _searchTerm;
    public string SearchTerm
    {
        get => _searchTerm;
        set => SetProperty(ref _searchTerm, value);
    }

    public MainViewModel()
    {
        _productService = new ProductService(); // Dependency Injection here in real app

        LoadProducts();

        AddCommand = new RelayCommand(OnAdd);
        EditCommand = new RelayCommand(OnEdit, CanExecuteEditOrDelete);
        DeleteCommand = new RelayCommand(OnDelete, CanExecuteEditOrDelete);
        SaveCommand = new RelayCommand(OnSave, CanExecuteSave);
        CancelCommand = new RelayCommand(OnCancel, () => IsEditing);
        SearchCommand = new RelayCommand(OnSearch);
    }

    private void LoadProducts()
    {
        Products = new ObservableCollection<ProductViewModel>(
            _productService.GetAllProducts().Select(p => new ProductViewModel(p)));
    }

    private void OnAdd()
    {
        CurrentProduct = new ProductViewModel();
        IsEditing = true;
        SelectedProduct = null;
    }

    private void OnEdit()
    {
        if (SelectedProduct != null)
        {
            CurrentProduct = new ProductViewModel(SelectedProduct.ToProductModel()); // Create a copy for editing
            IsEditing = true;
        }
    }

    private void OnDelete()
    {
        if (SelectedProduct != null && MessageBox.Show("Are you sure you want to delete this product?", "Confirm Delete", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
        {
            _productService.DeleteProduct(SelectedProduct.Id);
            LoadProducts();
            SelectedProduct = null;
        }
    }

    private void OnSave()
    {
        if (CurrentProduct != null)
        {
            var productModel = CurrentProduct.ToProductModel();
            if (productModel.Id == 0) // New product
            {
                _productService.AddProduct(productModel);
            }
            else // Existing product
            {
                _productService.UpdateProduct(productModel);
            }
            IsEditing = false;
            LoadProducts();
            SelectedProduct = Products.FirstOrDefault(p => p.Id == productModel.Id);
            CurrentProduct = null;
        }
    }

    private void OnCancel()
    {
        IsEditing = false;
        CurrentProduct = null;
    }

    private void OnSearch()
    {
        if (string.IsNullOrWhiteSpace(SearchTerm))
        {
            LoadProducts();
        }
        else
        {
            Products = new ObservableCollection<ProductViewModel>(
                _productService.SearchProducts(SearchTerm).Select(p => new ProductViewModel(p)));
        }
    }

    private bool CanExecuteEditOrDelete()
    {
        return SelectedProduct != null && !IsEditing;
    }

    private bool CanExecuteSave()
    {
        // Add validation logic here (e.g., check if Name is not empty, Price > 0)
        return CurrentProduct != null && !string.IsNullOrWhiteSpace(CurrentProduct.Name) && CurrentProduct.Price > 0;
    }
}