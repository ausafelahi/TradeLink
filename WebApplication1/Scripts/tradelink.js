function showToast(message, type) {
    type = type || 'success';
    var toast = $(
        '<div class="toast align-items-center text-bg-' + type +
        ' border-0 show" role="alert">' +
        '<div class="d-flex">' +
        '<div class="toast-body">' + message + '</div>' +
        '<button type="button" class="btn-close btn-close-white me-2 m-auto"' +
        ' data-bs-dismiss="toast"></button>' +
        '</div></div>'
    );
    $('.toast-container').append(toast);
    setTimeout(function () {
        toast.fadeOut(400, function () { $(this).remove(); });
    }, 3500);
}

function updateCartCount() {
    $.get('/Cart/Count', function (data) {
        $('#cartCount').text(data.count);
    });
}

function addToCart(productID, quantity) {
    quantity = quantity || 1;

    var token = $('input[name="__RequestVerificationToken"]').val();
    if (!token) {
        showToast('Session error. Please refresh.', 'danger');
        return;
    }

    $.ajax({
        url: '/Cart/AddToCart',
        type: 'POST',
        data: {
            productID: productID,
            quantity: quantity,
            __RequestVerificationToken: token
        },
        success: function (res) {
            if (res.success) {
                $('#cartCount').text(res.cartCount);
                showToast(res.message, 'success');
            } else {
                showToast(res.message, 'danger');
            }
        },
        error: function () {
            showToast('Something went wrong. Try again.', 'danger');
        }
    });
}

function initLiveSearch() {
    var searchBox = $('#searchBox');
    var searchResults = $('#searchResults');

    if (!searchBox.length) return;

    searchBox.on('input', function () {
        var term = $(this).val().trim();

        if (term.length < 2) {
            searchResults.hide().empty();
            return;
        }

        $.get('/Product/Search', { term: term }, function (data) {
            if (!data || data.length === 0) {
                searchResults.hide().empty();
                return;
            }

            var html = '';
            $.each(data, function (i, p) {
                var imgSrc = p.ProductImage
                    ? p.ProductImage.replace('~/', '/')
                    : '/Images/no-image.png';

                html += '<a href="/Product/Details/' + p.ProductID + '">' +
                    '<img src="' + imgSrc + '"' +
                    ' onerror="this.src=\'/Images/no-image.png\'" />' +
                    '<div>' +
                    '<div style="font-weight:500;">' + p.ProductName + '</div>' +
                    '<div style="color:#0d6efd;font-size:0.85rem;">' +
                    'Rs. ' + Number(p.Price).toLocaleString() +
                    '</div></div></a>';
            });

            searchResults.html(html).show();
        });
    });

    $(document).on('click', function (e) {
        if (!$(e.target).closest('#searchBox, #searchResults').length) {
            searchResults.hide();
        }
    });

    searchBox.on('keypress', function (e) {
        if (e.which === 13) goToSearch();
    });
}

function goToSearch() {
    var term = $('#searchBox').val().trim();
    if (term) {
        window.location.href = '/Product?search=' + encodeURIComponent(term);
    }
}

function initToastAutoDismiss() {
    setTimeout(function () {
        $('.toast').fadeOut(400);
    }, 4000);
}

function confirmDelete(message) {
    return confirm(message || 'Are you sure you want to delete this?');
}

function formatPKR(amount) {
    return 'Rs. ' + Math.round(amount).toLocaleString();
}

function updateQty(cartItemID, qty) {
    qty = parseInt(qty);
    if (isNaN(qty) || qty < 1) qty = 1;

    $('#qty-' + cartItemID).val(qty);

    var token = $('input[name="__RequestVerificationToken"]').val();

    $.ajax({
        url: '/Cart/UpdateQuantity',
        type: 'POST',
        data: {
            cartItemID: cartItemID,
            quantity: qty,
            __RequestVerificationToken: token
        },
        success: function (res) {
            if (res.success) {
                $('#subtotal-' + cartItemID).text(formatPKR(res.subtotal));
                $('#summarySubtotal').text(formatPKR(res.cartTotal));
                $('#summaryTax').text(formatPKR(res.tax));
                $('#summaryGrandTotal').text(formatPKR(res.grandTotal));
                $('#cartCount').text(res.cartCount);
            } else {
                showToast(res.message, 'danger');
            }
        },
        error: function () {
            showToast('Failed to update quantity.', 'danger');
        }
    });
}

function removeItem(cartItemID) {
    if (!confirmDelete('Remove this item from cart?')) return;

    var token = $('input[name="__RequestVerificationToken"]').val();

    $.ajax({
        url: '/Cart/RemoveItem',
        type: 'POST',
        data: {
            cartItemID: cartItemID,
            __RequestVerificationToken: token
        },
        success: function (res) {
            if (res.success) {
                $('#row-' + cartItemID).fadeOut(300, function () {
                    $(this).remove();
                });
                $('#summarySubtotal').text(formatPKR(res.cartTotal));
                $('#summaryTax').text(formatPKR(res.tax));
                $('#summaryGrandTotal').text(formatPKR(res.grandTotal));
                $('#cartCount').text(res.cartCount);

                if (res.isEmpty) {
                    setTimeout(function () { location.reload(); }, 400);
                }
            } else {
                showToast('Failed to remove item.', 'danger');
            }
        },
        error: function () {
            showToast('Something went wrong.', 'danger');
        }
    });
}

function updateStatus(orderID, status) {
    $.ajax({
        url: '/Admin/UpdateOrderStatus',
        type: 'POST',
        data: { orderID: orderID, status: status },
        success: function (res) {
            if (res.success) {
                showToast(res.message, 'success');
                setTimeout(function () { location.reload(); }, 1000);
            } else {
                showToast('Failed to update status.', 'danger');
            }
        },
        error: function () {
            showToast('Something went wrong.', 'danger');
        }
    });
}

function deleteProduct(id) {
    if (!confirmDelete('Delete this product? This cannot be undone.')) return;
    $.ajax({
        url: '/Admin/DeleteProduct',
        type: 'POST',
        data: { id: id },
        success: function (res) {
            if (res.success) {
                showToast('Product deleted.', 'success');
                setTimeout(function () { location.reload(); }, 800);
            } else {
                showToast(res.message, 'danger');
            }
        }
    });
}

function deleteCat(id) {
    if (!confirmDelete('Delete this category?')) return;
    $.ajax({
        url: '/Admin/DeleteCategory',
        type: 'POST',
        data: { id: id },
        success: function (res) {
            if (res.success) {
                showToast('Category deleted.', 'success');
                setTimeout(function () { location.reload(); }, 800);
            } else {
                showToast(res.message, 'danger');
            }
        }
    });
}

function editProduct(id, name, desc, price, stock, catID, img) {
    $('#editProductID').val(id);
    $('#editProductName').val(name);
    $('#editDescription').val(desc);
    $('#editPrice').val(price);
    $('#editStock').val(stock);
    $('#editCategoryID').val(catID);
    $('#editImage').val(img);
    $('#editProductModal').modal('show');
}

function editCat(id, name) {
    $('#editCatID').val(id);
    $('#editCatName').val(name);
    $('#editCatModal').modal('show');
}

$(document).ready(function () {
    initLiveSearch();
    initToastAutoDismiss();
    updateCartCount();
});