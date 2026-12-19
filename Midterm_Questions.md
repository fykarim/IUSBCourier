Q1 [8 points] Describe the simple linear regression model, Y ~ X in your own words. State the model for the conditional mean and conditional variance, and describe the assumptions used for estimation and for small-sample t tests/confidence statements. Briefly explain the role of the errors.

Q2 [16 points] Use United Nations data (Data file: UN11) of alr4 package to study **log(fertility)** as the response and **log(ppgdp)** as the predictor.

(a) [3 points] Draw a scatterplot of log(fertility) versus log(ppgdp) and add the fitted simple linear regression line. Comment briefly on whether a straight-line mean and roughly constant variance appear plausible.

(b) [3 points] Test $H_0 : \beta_1 = 0$ versus $H_a : \beta_1 < 0$. Report the test statistic, degrees of freedom, $p$-value, and a one-sentence conclusion in context.

(c) [2 points] Report $R^2$ and explain what it means for this fitted regression. Do not interpret $R^2$ as evidence of causation or as proof that the model is adequate.

(d) [3 points] For a new locality with ppgdp = 1000, obtain a point prediction and a 95% prediction interval for fertility. Be explicit about the transformation/back-transformation used in your answer.

(e) [2 points] Identify the locality with the largest positive residual and the locality with the largest negative residual from the log-log regression. Give the residual values and identify what an unusually positive or negative residual means in this context.

(f) [3 points] Assuming the population is normally distributed, estimate the 90th percentile of the conditional distribution of fertility given ppgdp = 2000. Clearly distinguish the conditional mean from the conditional distribution and state the scale on which you perform the calculation.

Q3 [16 points] (Data file: water) Can Southern California’s water supply in future years be predicted from past data? One factor affecting water availability is stream runoff. If runoff could be predicted, engineers, planners, and policy makers could do their jobs more efficiently. The data file contains 43 years’ worth of precipitation measurements taken at six sites in the Sierra Nevada mountains (labeled APMAM, APSAB, APSLAKE, OPBPC, OPRC, and OPSLAKE) and stream runoff volume at a site near Bishop, California, labeled BSAAM.

For this problem, consider the regression problem with response BSAAM, and two predictors as regressors given by APMAM and OPBPC.

(a) [3 points] Examine the scatterplot matrix for (BSAAM, APMAM, OPBPC). Comment on the marginal relationships and on the relationship between the two predictors.

(b) [5 points] Obtain added-variable plots for APMAM and OPBPC. Explain what each plot isolates, and state whether each predictor contributes useful information after adjusting for the other predictor.

(c) [4 points] Fit the multiple regression model BSAAM ~ APMAM + OPBPC. Report the coefficient estimates, residual standard error, $R^2$, and the individual $t$ tests. Interpret at least one coefficient as an adjusted rate of change.

(d) [4 points] For one coefficient that is not clearly different from zero, explain why the simple-regression relationship and the multiple-regression relationship need not give the same conclusion. Use the correlation between predictors and the idea of an adjusted effect in your explanation.

Q4 [12 points] (Data file: MinnWater) The data provide yearly water usage in Minnesota for the period 1988–2011. For the response variable “log(perCapitalUse)”, the logarithm of $10^6$ muniUse/muniPop which rescales to thousands of gallons per person, and the following regressors: year, muniPrecip

(a) [4 points] Fit log(perCapitalUse) ~ year + muniPrecip. Report and interpret the estimated coefficient for year, holding muniPrecip fixed.

(b) [3 points] Interpret the estimated coefficient for muniPrecip in context. State explicitly what is held fixed and be careful that the response is on the logarithmic scale.

(c) [3 points] Determine whether there is evidence of increasing municipal water usage per capita over time. Report the relevant test statistic and $p$-value, and write a conclusion.

(d) [2 points] Explain why the conclusion should be expressed as association/prediction rather than causation for these observational data.

Q5 [10 points] (Data file: Transact) The data consists of a sample of branches of a large Australian bank (Cunningham and Heathcote, 1989). Each branch makes transactions of two types, and for each of the branches we have recorded the number t1 of type 1 transactions and the number t2 of type 2 transactions. The response is time, the total minutes of labor used by the branch.

If the following linear regression model is appropriate,

$E(time|t1, t2) = \beta_0 + \beta_1 t1 + \beta_2 t2$

give the estimates for the following quantities:

(a) [3 points] Using the fitted regression and the regression of t2 on t1, obtain the estimated mean function E(time | t1). Explain why the coefficient of t1 can differ from the coefficient in the full model.

(b) [3 points] Obtain the variance relationship for Var(time | t1) in terms of the residual variance from the full model, beta2, and Var(t2 | t1).

(c) [4 points] Explain the statistical idea behind the relationship in part (b). In particular, what happens to conditional variance when a predictor is omitted, and under what circumstances can dropping a predictor leave a useful linear mean function?

Q6 [16 points] (Data file: cathedral) The data file gives Height = nave height and Length = total length, both in feet, for medieval English cathedrals. The cathedrals can be classified according to their architectural style, either Romanesque or the later Gothic style. Some cathedrals have both a Gothic and a Romanesque part, each of differing height; these cathedrals are included twice. Names of the cathedrals are also provided in the file. The data were provided by Stephen Jay Gould based on plans given by Clapham (1934).

(a) [4 points] Draw a graph of Length versus Height using different symbols for the two styles. Fit and display the simple regression relationship within each style. Comment on whether the slopes appear parallel and whether curvature might be present.

(b) [4 points] Fit the interaction model Length ~ Height * Style. State the null hypothesis that the two style-specific slopes are equal, and use an appropriate test to evaluate it. Interpret the result in terms of parallel versus nonparallel regression lines.

(c) [4 points] Fit a quadratic model that includes Height^2 and allows the quadratic relationship to be evaluated. Use an appropriate test or nested-model comparison to determine whether the quadratic term adds evidence of curvature. Discuss why high-order polynomial extrapolation outside the observed Height range should be treated cautiously.

(d) [4 points] Based on your fitted model(s), summarize the differences between Romanesque and Gothic cathedrals. Your answer must distinguish (i) differences in intercepts/levels, (ii) differences in slopes if supported, and (iii) evidence of curvature.

Q7 [12 points]

(a) Splines [4 points] Use the Old Faithful data (oldfaith). Fit a cubic B-spline regression for Interval as a function of Duration with a small basis dimension (for example, df = 4). Plot the fitted curve over the data. Explain why a spline can be preferable to a high-degree polynomial when local features of the mean function matter, and explain what changing the basis dimension does.

(b) Principal components [4 points] Use the Rateprof data. Standardize the five ratings and perform principal component analysis. Report the proportion and cumulative proportion of variance explained. State how many components you would retain to capture about 90% of the total variance, and explain why PCA can be useful when several predictors are highly correlated. Also state why the scaling choice matters.

(c) Missing data [4 points] Use the Minnesota land-sale example discussed in the textbook (MinnLand). Suppose a key predictor is missing for more than half the observations. Explain when complete-case analysis can be reasonable, define missing at random (MAR) in the textbook sense, and explain why naive deletion can be misleading when missingness depends on the value that would have been observed.

Q8 [10 points] – One-paragraph synthesis essay

Write one well-developed paragraph (roughly 150–250 words) that synthesizes how you should approach and communicate an applied linear regression analysis. Your paragraph should explain why regression is more than fitting a line and should connect at least four ideas from Weeks 1–8. Address the role of initial graphs and the conditional mean/variance, model choice or transformations/complex regressors, marginal versus adjusted effects, inference or prediction, and the distinction between association and causation. Explain why a large $R^2$ or a statistically significant coefficient, by itself, is not enough to establish that a model is useful or that a causal claim is justified.

Your response must be one paragraph. Use course terminology and write in complete sentences. No R computation is required.
