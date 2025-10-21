using ProductManagement.BusinessLogic; // Đảm bảo bạn đã tham chiếu ProductManagement.BusinessLogic
using ProductManagement.DataAccess;     // Đảm bảo bạn đã tham chiếu ProductManagement.DataAccess
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using System.Windows; // Dùng cho MessageBox

namespace ProductManagementWPF.ViewModels
{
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
            set
            {
                SetProperty(ref _selectedProduct, value);
                // Cập nhật trạng thái của các lệnh khi SelectedProduct thay đổi
                // CommandManager.InvalidateRequerySuggested() có thể được sử dụng
                // nếu bạn muốn cập nhật trạng thái ngay lập tức, nhưng thường
                // chỉ cần gọi lại CanExecute khi UI cần cập nhật.
                ((RelayCommand)EditCommand).RaiseCanExecuteChanged();
                ((RelayCommand)DeleteCommand).RaiseCanExecuteChanged();
            }
        }

        private ProductViewModel _currentProduct; // For editing/adding
        public ProductViewModel CurrentProduct
        {
            get => _currentProduct;
            set
            {
                SetProperty(ref _currentProduct, value);
                // Cập nhật trạng thái của lệnh Save khi CurrentProduct thay đổi
                ((RelayCommand)SaveCommand).RaiseCanExecuteChanged();
            }
        }

        private bool _isEditing;
        public bool IsEditing
        {
            get => _isEditing;
            set
            {
                SetProperty(ref _isEditing, value);
                // Cập nhật trạng thái của các lệnh khi IsEditing thay đổi
                ((RelayCommand)AddCommand).RaiseCanExecuteChanged();
                ((RelayCommand)EditCommand).RaiseCanExecuteChanged();
                ((RelayCommand)DeleteCommand).RaiseCanExecuteChanged();
                ((RelayCommand)SaveCommand).RaiseCanExecuteChanged();
                ((RelayCommand)CancelCommand).RaiseCanExecuteChanged();
            }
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
            _productService = new ProductService(); // Trong một ứng dụng thực tế, nên dùng Dependency Injection

            LoadProducts(); // Tải danh sách sản phẩm khi ViewModel được khởi tạo

            // Khởi tạo các lệnh
            AddCommand = new RelayCommand(OnAdd, CanAdd);
            EditCommand = new RelayCommand(OnEdit, CanEdit);
            DeleteCommand = new RelayCommand(OnDelete, CanDelete);
            SaveCommand = new RelayCommand(OnSave, CanSave);
            CancelCommand = new RelayCommand(OnCancel, CanCancel);
            SearchCommand = new RelayCommand(OnSearch);
        }

        private void LoadProducts()
        {
            Products = new ObservableCollection<ProductViewModel>(
                _productService.GetAllProducts().Select(p => new ProductViewModel(p)));
        }

        // --- Command Execution Methods ---
        private void OnAdd()
        {
            CurrentProduct = new ProductViewModel(); // Tạo sản phẩm mới
            IsEditing = true;
            SelectedProduct = null; // Bỏ chọn sản phẩm hiện tại
        }

        private void OnEdit()
        {
            if (SelectedProduct != null)
            {
                // Tạo một bản sao để chỉnh sửa, tránh thay đổi trực tiếp trên danh sách
                CurrentProduct = new ProductViewModel(SelectedProduct.ToProductModel());
                IsEditing = true;
            }
        }

        private void OnDelete()
        {
            if (SelectedProduct != null && MessageBox.Show($"Are you sure you want to delete product '{SelectedProduct.Name}'?", "Confirm Delete", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                _productService.DeleteProduct(SelectedProduct.Id);
                LoadProducts(); // Tải lại danh sách sau khi xóa
                SelectedProduct = null;
                MessageBox.Show("Product deleted successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void OnSave()
        {
            if (CurrentProduct != null)
            {
                var productModel = CurrentProduct.ToProductModel();
                if (productModel.Id == 0) // Đây là sản phẩm mới (Id chưa được gán)
                {
                    _productService.AddProduct(productModel);
                    MessageBox.Show("Product added successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else // Đây là sản phẩm hiện có
                {
                    _productService.UpdateProduct(productModel);
                    MessageBox.Show("Product updated successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                IsEditing = false;
                LoadProducts(); // Tải lại danh sách để hiển thị thay đổi
                // Cố gắng chọn lại sản phẩm vừa được lưu/thêm
                SelectedProduct = Products.FirstOrDefault(p => p.Id == productModel.Id);
                CurrentProduct = null; // Xóa sản phẩm hiện tại khỏi form chỉnh sửa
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
                LoadProducts(); // Nếu ô tìm kiếm trống, hiển thị tất cả sản phẩm
            }
            else
            {
                Products = new ObservableCollection<ProductViewModel>(
                    _productService.SearchProducts(SearchTerm).Select(p => new ProductViewModel(p)));
            }
        }

        // --- Command CanExecute Methods ---
        private bool CanAdd()
        {
            return !IsEditing; // Không cho phép thêm khi đang chỉnh sửa/thêm một sản phẩm khác
        }

        private bool CanEdit()
        {
            return SelectedProduct != null && !IsEditing; // Chỉ cho phép chỉnh sửa khi có sản phẩm được chọn và không đang chỉnh sửa/thêm
        }

        private bool CanDelete()
        {
            return SelectedProduct != null && !IsEditing; // Chỉ cho phép xóa khi có sản phẩm được chọn và không đang chỉnh sửa/thêm
        }

        private bool CanSave()
        {
            // Cho phép lưu khi đang chỉnh sửa và CurrentProduct hợp lệ
            // Thêm logic kiểm tra tính hợp lệ của dữ liệu (e.g., Name không rỗng, Price > 0)
            return IsEditing && CurrentProduct != null &&
                   !string.IsNullOrWhiteSpace(CurrentProduct.Name) &&
                   CurrentProduct.Price > 0;
        }

        private bool CanCancel()
        {
            return IsEditing; // Chỉ cho phép hủy khi đang trong chế độ chỉnh sửa/thêm
        }
    }
}