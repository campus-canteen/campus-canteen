// Runs before every spec file (angular.json, test `setupFiles`). `CartStore` keeps the cart in `sessionStorage` (D57),
// which jsdom shares across the specs of a file: each spec starts with none, so no cart leaks from the one before.
beforeEach(() => sessionStorage.clear());
