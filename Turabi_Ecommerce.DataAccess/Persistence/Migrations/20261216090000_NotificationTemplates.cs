using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Turabi_Ecommerce.DataAccess.Persistence.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261216090000_NotificationTemplates")]
public sealed class SeedNotificationTemplates : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            INSERT INTO [dbo].[SystemLookups]
                ([Type], [Code], [Name], [Subject], [Body], [IsActive], [SortOrder], [CreatedAt], [IsDeleted])
            SELECT N'NOTIFICATION_TEMPLATE', seed.Code, REPLACE(seed.Code, '_', ' '),
                   seed.Title, seed.Body, 1, 0, SYSUTCDATETIME(), 0
            FROM (VALUES
                (N'UI_IMAGE_LIMIT', N'Image selection invalid', N'Remove an image before adding another.'),
                (N'UI_IMAGE_SELECTION', N'Image selection invalid', N'Select up to {Quantity} JPEG, JFIF, PNG, or WebP images, each no larger than 5 MB.'),
                (N'UI_IMAGE_UPLOAD_FAILED', N'Image action failed', N'Could not upload the image.'),
                (N'UI_IMAGE_UPDATE_FAILED', N'Image action failed', N'Could not update the image.'),
                (N'UI_PHOTO_UPDATED', N'Photo updated', N'Your photo was saved.'),
                (N'UI_PHOTO_REMOVED', N'Photo removed', N'Your photo was removed.'),
                (N'UI_SESSION_CHECK_FAILED', N'Session check', N'Unable to verify your session. Sign in again to continue.'),
                (N'UI_SESSION_EXPIRED', N'Session expired', N'Sign in again to continue.'),
                (N'UI_DASHBOARD_FAILED', N'Sign in', N'Unable to open your dashboard. Please try again.'),
                (N'UI_SESSION_START_FAILED', N'Sign in', N'Unable to start the session. Please sign in again.'),
                (N'UI_SIGNED_IN', N'Sign in', N'Signed in successfully.'),
                (N'UI_SIGN_IN_UNAVAILABLE', N'Sign in', N'The sign-in server is unavailable. Try again in a moment.'),
                (N'UI_SIGN_IN_FAILED', N'Sign in', N'Unable to sign in. Please try again.'),
                (N'UI_REGISTER_FAILED', N'Registration failed', N'Unable to create the account.'),
                (N'UI_REGISTERED', N'Account created', N'Account created. You can now sign in.'),
                (N'UI_REGISTER_SIGN_IN', N'Account created', N'Your account is ready. Sign in to continue.'),
                (N'UI_CUSTOMER_DEACTIVATED', N'Customer status updated', N'Customer deactivated.'),
                (N'UI_CUSTOMER_REACTIVATED', N'Customer status updated', N'Customer reactivated.'),
                (N'UI_CUSTOMER_STATUS_FAILED', N'Customer status update failed', N'Unable to update the customer status.'),
                (N'UI_INVALID_QUANTITY', N'Invalid quantity', N'Enter a whole quantity of at least 1.'),
                (N'UI_CART_CLEARED', N'Cart cleared', N'All items were removed from your cart.'),
                (N'UI_CART_CLEAR_FAILED', N'Could not clear cart', N'Some items may still be in your cart.'),
                (N'UI_CART_EMPTY', N'Cart is empty', N'Add a product before checkout.'),
                (N'UI_OUT_OF_STOCK', N'Out of stock', N'This product is currently unavailable.'),
                (N'UI_INSUFFICIENT_STOCK', N'Insufficient stock', N'The requested quantity exceeds available stock.'),
                (N'UI_CART_FAILED', N'Cart action failed', N'Unable to update your cart or complete checkout.'),
                (N'UI_CART_ADD_FAILED', N'Could not add to cart', N'Unable to add this product to your cart.'),
                (N'UI_CART_ADDED', N'Added to cart', N'{ProductName} was added to your cart.'),
                (N'UI_ORDER_CANCELLED', N'Order cancelled', N'Your order was cancelled.'),
                (N'UI_CANCEL_FAILED', N'Cancellation failed', N'Could not cancel this order.'),
                (N'UI_CATEGORY_SAVE_FAILED', N'Category', N'Unable to save the category.'),
                (N'UI_CATEGORY_SAVED', N'Category', N'Category saved.'),
                (N'UI_CATEGORY_DELETE_FAILED', N'Category', N'Unable to delete the category.'),
                (N'UI_CATEGORY_DELETED', N'Category', N'Category deleted.'),
                (N'UI_SIGN_OUT_FAILED', N'Sign out failed', N'Unable to sign out.'),
                (N'UI_SIGNED_OUT', N'Signed out', N'You have been signed out.'),
                (N'UI_ORDERS_FAILED', N'Orders', N'Unable to load orders.'),
                (N'UI_STATUS_FAILED', N'Order', N'Unable to update order status.'),
                (N'UI_STATUS_UPDATED', N'Order', N'Order status updated to {OrderStatus} successfully.'),
                (N'UI_PRODUCT_SAVE_FAILED', N'Product', N'Unable to save the product.'),
                (N'UI_PRODUCT_CREATED', N'Product', N'Product created.'),
                (N'UI_PRODUCT_UPDATED', N'Product', N'Product updated.'),
                (N'UI_PRODUCT_DELETE_FAILED', N'Product', N'Unable to delete the product.'),
                (N'UI_PRODUCT_DELETED', N'Product', N'Product deleted.'),
                (N'UI_LOOKUP_SAVE_FAILED', N'Lookup', N'Unable to update the lookup.'),
                (N'UI_LOOKUP_SAVED', N'Lookup', N'Lookup updated.'),
                (N'ADMIN_NEW_ORDER', N'New order #{OrderId}', N'A customer completed checkout.'),
                (N'ADMIN_ORDER_CANCELLED', N'Order cancelled #{OrderId}', N'The customer cancelled the order.'),
                (N'ADMIN_ORDER_STATUS', N'Order status changed #{OrderId}', N'Status changed to {OrderStatus}.'),
                (N'CUSTOMER_ORDER_CANCELLED', N'Order cancelled #{OrderId}', N'Your order was cancelled.'),
                (N'CUSTOMER_ORDER_STATUS', N'Order status changed #{OrderId}', N'Your order is now {OrderStatus}.'),
                (N'STOCK_RESTORED', N'Stock restored', N'{ProductName} is back in stock.'),
                (N'STOCK_EMPTY', N'Out of stock', N'{ProductName} is out of stock.'),
                (N'STOCK_LOW', N'Low stock', N'{ProductName} has only {Quantity} units remaining.'),
                (N'UI_QUANTITY_UPDATED', N'Quantity updated', N'Your cart quantity was updated.'),
                (N'UI_ITEM_REMOVED', N'Item removed', N'The item was removed from your cart.'),
                (N'UI_ORDER_PLACED', N'Order placed', N'Your order was placed successfully.'),
                (N'UI_LOGIN_REQUIRED', N'Sign in', N'Email and password are required.'),
                (N'UI_LOGIN_INVALID', N'Sign in', N'Invalid email or password.'),
                (N'UI_ACCOUNT_INACTIVE', N'Sign in', N'Your account is inactive. Contact an administrator to reactivate it.'),
                (N'UI_ACCOUNT_CHANGED', N'Sign in', N'Account changed. Sign in again.'),
                (N'UI_REGISTER_REQUIRED', N'Registration failed', N'All fields are required.'),
                (N'UI_EMAIL_TAKEN', N'Registration failed', N'Email already exists.')
            ) seed(Code, Title, Body)
            WHERE NOT EXISTS (
                SELECT 1 FROM [dbo].[SystemLookups] existing
                WHERE existing.[Type] = N'NOTIFICATION_TEMPLATE' AND existing.Code = seed.Code
            );
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Preserve existing and administrator-edited content on rollback.
    }
}
